using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using AC = Avalonia.Controls;
using AM = Avalonia.Media;

namespace System.Windows.Forms;

/// <summary>Character formatting of one character of a <see cref="RichTextBox"/> (null members inherit the control's font/colour).</summary>
internal readonly record struct RichCharFormat(bool Bold, bool Italic, bool Underline, bool Strikeout, bool Link, bool Hidden, bool Superscript, bool Subscript, Color? Color, string? Face, float? SizePoints);

internal readonly record struct RichParaFormat(bool Bullet, HorizontalAlignment Alignment);

/// <summary>
/// RichTextBox with a formatted document model. Read-only boxes (which is how GitExtensions shows commit
/// information) render the model as formatted, selectable text with clickable links; editable boxes use a plain
/// Avalonia TextBox. The RichEdit messages applications send (EM_GET/SETCHARFORMAT, EM_GET/SETPARAFORMAT, ...)
/// arrive through <see cref="MessageBridge"/>; hidden text (\v in RTF) is part of Text but not displayed, as in RichEdit.
/// </summary>
public class RichTextBox : TextBoxBase
{
    private readonly StringBuilder _text = new();
    private readonly List<RichCharFormat> _fmt = [];
    private readonly List<RichParaFormat> _para = [];
    private RichCharFormat _default;
    private RichCharFormat? _insertFormat;
    private RichParaFormat _insertPara;
    private int _selStart, _selLength;
    private bool _rebuildPosted;
    private int _eventMask;
    private Size _lastContentSize = new(-1, -1);
    private AC.SelectableTextBlock? _viewer;
    private int[] _displayToModel = [];
    private List<(int Start, int Length, string? Url)> _autoLinks = [];

    public RichTextBox() { Multiline = true; }
    protected override Size DefaultSize => new(100, 96);

    private bool ViewerMode => ReadOnly;

    // ---- native -------------------------------------------------------------------------------------------

    internal override AC.Control? CreateContentNative()
    {
        if (!ViewerMode)
        {
            AC.Control box = base.CreateContentNative()!;
            if (Box is null && box is AC.TextBox tb) tb.Text = _text.ToString();
            return box;
        }
        _viewer = new AC.SelectableTextBlock
        {
            TextWrapping = WordWrap ? AM.TextWrapping.Wrap : AM.TextWrapping.NoWrap,
            Padding = BorderStyle == BorderStyle.None ? new Avalonia.Thickness(0) : new Avalonia.Thickness(3, 2),
            Background = AM.Brushes.Transparent,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top,
            Cursor = new Avalonia.Input.Cursor(StandardCursorType.Ibeam),
        };
        ApplyFont(_viewer);
        _viewer.PointerMoved += (_, e) =>
        {
            bool overLink = LinkAt(e.GetPosition(_viewer)) is not null;
            _viewer.Cursor = new Avalonia.Input.Cursor(overLink ? StandardCursorType.Hand : StandardCursorType.Ibeam);
        };
        _viewer.PointerReleased += (_, e) =>
        {
            if (e.InitialPressMouseButton != MouseButton.Left || _viewer.SelectedText.Length > 0) return;
            if (LinkAt(e.GetPosition(_viewer)) is { } link)
            {
                OnLinkClicked(new LinkClickedEventArgs(link.Text, link.Start, link.Length));
            }
        };
        AC.Control root = _viewer;
        if (ScrollBars != RichTextBoxScrollBars.None)
        {
            root = new AC.ScrollViewer
            {
                Content = _viewer,
                HorizontalScrollBarVisibility = WordWrap ? AC.Primitives.ScrollBarVisibility.Disabled : AC.Primitives.ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = AC.Primitives.ScrollBarVisibility.Auto,
            };
        }
        if (BorderStyle != BorderStyle.None)
        {
            root = new AC.Border { Child = root, BorderThickness = new Avalonia.Thickness(1), BorderBrush = AM.Brushes.Gray, Background = AM.Brushes.White };
        }
        PostRebuild();
        return root;
    }

    public override bool ReadOnly
    {
        get => base.ReadOnly;
        set
        {
            if (base.ReadOnly == value) return;
            string text = Text;
            base.ReadOnly = value;
            if (_native is null) return;
            if (!value) { _viewer = null; RecreateContentNative(); if (Box is not null) Box.Text = text; }
            else { RecreateContentNative(); }
        }
    }

    // ---- text and selection ----------------------------------------------------------------------------

    public override string Text
    {
        get => ViewerMode || Box is null ? _text.ToString() : base.Text;
        set
        {
            value ??= "";
            if (ViewerMode || Box is null)
            {
                _text.Clear().Append(value);
                _fmt.Clear();
                _para.Clear();
                for (int i = 0; i < value.Length; i++) { _fmt.Add(_default); _para.Add(default); }
                _selStart = Math.Min(_selStart, value.Length);
                _selLength = 0;
                _insertFormat = null;
                PostRebuild();
            }
            base.Text = value;
        }
    }

    public override int SelectionStart
    {
        get => ViewerMode ? _selStart : base.SelectionStart;
        set
        {
            if (!ViewerMode) { base.SelectionStart = value; return; }
            _selStart = Math.Clamp(value, 0, _text.Length);
            _selLength = Math.Min(_selLength, _text.Length - _selStart);
            _insertFormat = null;
        }
    }

    public override int SelectionLength
    {
        get => ViewerMode ? _selLength : base.SelectionLength;
        set
        {
            if (!ViewerMode) { base.SelectionLength = value; return; }
            _selLength = Math.Clamp(value, 0, _text.Length - _selStart);
            _insertFormat = null;
        }
    }

    public override string SelectedText
    {
        get => ViewerMode ? _text.ToString(_selStart, _selLength) : base.SelectedText;
        set
        {
            if (!ViewerMode) { base.SelectedText = value; return; }
            ReplaceSelection(value ?? "", null);
        }
    }

    /// <summary>Replaces the selection, inheriting the format of the replaced text / preceding character as RichEdit does.</summary>
    private void ReplaceSelection(string value, Func<int, RichCharFormat, RichCharFormat>? format)
    {
        // Typed/inserted text continues the preceding character's format, except hidden text and links (RichEdit
        // does not extend those; GitExtensions relies on it when it appends hidden link targets).
        RichCharFormat f = _insertFormat ?? (_selLength > 0 ? _fmt[_selStart] : _selStart > 0 ? _fmt[_selStart - 1] with { Hidden = false, Link = false } : _default);
        RichParaFormat p = _selStart > 0 && _text[_selStart - 1] != '\n' ? _para[_selStart - 1] : _insertPara;
        _text.Remove(_selStart, _selLength);
        _fmt.RemoveRange(_selStart, _selLength);
        _para.RemoveRange(_selStart, _selLength);
        _text.Insert(_selStart, value);
        for (int i = 0; i < value.Length; i++)
        {
            _fmt.Insert(_selStart + i, format?.Invoke(i, f) ?? f);
            _para.Insert(_selStart + i, p);
        }
        _selStart += value.Length;
        _selLength = 0;
        _insertFormat = null;
        base.Text = _text.ToString();
        PostRebuild();
    }

    public Color SelectionColor
    {
        get => CurrentFormat.Color ?? ForeColor;
        set => ApplyToSelection(f => f with { Color = value });
    }

    public Color SelectionBackColor { get; set; }

    public Font? SelectionFont
    {
        get
        {
            RichCharFormat f = CurrentFormat;
            FontStyle st = (f.Bold ? FontStyle.Bold : 0) | (f.Italic ? FontStyle.Italic : 0) | (f.Underline ? FontStyle.Underline : 0) | (f.Strikeout ? FontStyle.Strikeout : 0);
            return new Font(f.Face ?? Font.FontFamily.Name, f.SizePoints ?? Font.Size, st);
        }
        set
        {
            if (value is null) return;
            ApplyToSelection(f => f with { Bold = value.Bold, Italic = value.Italic, Underline = value.Underline, Strikeout = value.Strikeout, Face = value.FontFamily.Name, SizePoints = value.Size });
        }
    }

    public HorizontalAlignment SelectionAlignment
    {
        get => _selStart < _para.Count ? _para[_selStart].Alignment : _insertPara.Alignment;
        set => ApplyToParagraphs(p => p with { Alignment = value });
    }

    public bool SelectionBullet
    {
        get => _selStart < _para.Count ? _para[_selStart].Bullet : _insertPara.Bullet;
        set => ApplyToParagraphs(p => p with { Bullet = value });
    }

    private RichCharFormat CurrentFormat => _insertFormat ?? (_selLength > 0 || _selStart < _fmt.Count ? (_selStart < _fmt.Count ? _fmt[_selStart] : _default) : _selStart > 0 ? _fmt[_selStart - 1] : _default);

    private void ApplyToSelection(Func<RichCharFormat, RichCharFormat> change)
    {
        if (_selLength == 0) { _insertFormat = change(CurrentFormat); return; }
        for (int i = _selStart; i < _selStart + _selLength; i++) _fmt[i] = change(_fmt[i]);
        PostRebuild();
    }

    private void ApplyToParagraphs(Func<RichParaFormat, RichParaFormat> change)
    {
        _insertPara = change(_insertPara);
        if (_text.Length == 0) return;
        int from = _selStart, to = _selStart + _selLength;
        while (from > 0 && _text[from - 1] != '\n') from--;
        while (to < _text.Length && _text[to] != '\n') to++;
        for (int i = from; i < Math.Min(to + 1, _para.Count); i++) _para[i] = change(_para[i]);
        PostRebuild();
    }

    // ---- RTF (the subset GitExtensions round-trips: text, \par, \v hidden text, unicode escapes) -----------

    public string Rtf
    {
        get => ToRtf(0, _text.Length);
        set { Text = ""; SelectedRtf = value; }
    }

    public string SelectedRtf
    {
        get => ViewerMode ? ToRtf(_selStart, _selLength) : SelectedText;
        set
        {
            if (!ViewerMode) { SelectedText = value; return; }
            (string text, List<bool> hidden, bool hiddenAtEnd) = ParseRtf(value ?? "");
            RichCharFormat basis = CurrentFormat;
            ReplaceSelection(text, (i, f) => f with { Hidden = hidden[i] });
            // As in RichEdit, the insertion point takes the formatting in effect at the end of the inserted RTF.
            _insertFormat = basis with { Hidden = hiddenAtEnd };
        }
    }

    private string ToRtf(int start, int length)
    {
        StringBuilder sb = new(@"{\rtf1\ansi ");
        bool hidden = false;
        for (int i = start; i < start + length; i++)
        {
            if (_fmt[i].Hidden != hidden) { hidden = _fmt[i].Hidden; sb.Append(hidden ? @"\v " : @"\v0 "); }
            char c = _text[i];
            if (c == '\n') sb.Append(@"\par ");
            else if (c is '\\' or '{' or '}') sb.Append('\\').Append(c);
            else if (c > 0x7f) sb.Append(@"\u").Append((short)c).Append('?');
            else if (c != '\r') sb.Append(c);
        }
        if (hidden) sb.Append(@"\v0 ");
        return sb.Append('}').ToString();
    }

    private static (string Text, List<bool> Hidden, bool HiddenAtEnd) ParseRtf(string rtf)
    {
        StringBuilder text = new();
        List<bool> hiddenFlags = [];
        Stack<bool> groups = new();
        bool hidden = false;
        int skipDepth = -1;
        int i = 0;
        void Emit(char c) { if (skipDepth < 0) { text.Append(c); hiddenFlags.Add(hidden); } }
        while (i < rtf.Length)
        {
            char c = rtf[i];
            if (c == '{') { groups.Push(hidden); i++; if (i + 1 < rtf.Length && rtf[i] == '\\' && rtf[i + 1] == '*' && skipDepth < 0) skipDepth = groups.Count; continue; }
            if (c == '}') { if (skipDepth == groups.Count) skipDepth = -1; if (groups.Count > 0) hidden = groups.Pop(); i++; continue; }
            if (c is '\r' or '\n') { i++; continue; }
            if (c != '\\') { Emit(c); i++; continue; }
            i++;
            if (i >= rtf.Length) break;
            char n = rtf[i];
            if (n is '\\' or '{' or '}') { Emit(n); i++; continue; }
            if (n == '\'') { if (i + 2 < rtf.Length) Emit((char)Convert.ToInt32(rtf.Substring(i + 1, 2), 16)); i += 3; continue; }
            if (!char.IsLetter(n)) { i++; continue; }
            int ws = i;
            while (i < rtf.Length && char.IsLetter(rtf[i])) i++;
            string word = rtf[ws..i];
            int ps = i;
            if (i < rtf.Length && (rtf[i] == '-' || char.IsDigit(rtf[i]))) { i++; while (i < rtf.Length && char.IsDigit(rtf[i])) i++; }
            int? param = i > ps ? int.Parse(rtf[ps..i]) : null;
            if (i < rtf.Length && rtf[i] == ' ') i++;
            switch (word)
            {
                case "v": hidden = param != 0; break;
                case "par" or "line": Emit('\n'); break;
                case "tab": Emit('\t'); break;
                case "u" when param is int u: Emit((char)(short)u); if (i < rtf.Length && rtf[i] == '?') i++; break;
                case "fonttbl" or "colortbl" or "stylesheet" or "info" when skipDepth < 0: skipDepth = groups.Count; break;
            }
        }
        return (text.ToString(), hiddenFlags, hidden);
    }

    // ---- RichEdit messages -----------------------------------------------------------------------------

    private const int WM_SETREDRAW = 0x000B, EM_GETCHARFORMAT = 0x043A, EM_SETCHARFORMAT = 0x0444, EM_SETEVENTMASK = 0x0445,
        EM_GETEVENTMASK = 0x043B, EM_GETPARAFORMAT = 0x043D, EM_SETPARAFORMAT = 0x0447, EM_GETSCROLLPOS = 0x04DD, EM_SETSCROLLPOS = 0x04DE;
    private const int SCF_SELECTION = 1, SCF_WORD = 2, SCF_ALL = 4;
    private const uint CFM_BOLD = 1, CFM_ITALIC = 2, CFM_UNDERLINE = 4, CFM_STRIKEOUT = 8, CFM_LINK = 0x20, CFM_HIDDEN = 0x100,
        CFM_SUBSCRIPT = 0x30000, CFM_WEIGHT = 0x400000, CFM_UNDERLINETYPE = 0x800000, CFM_FACE = 0x20000000, CFM_COLOR = 0x40000000, CFM_SIZE = 0x80000000;
    private const uint CFE_AUTOCOLOR = 0x40000000, CFE_SUBSCRIPT = 0x10000, CFE_SUPERSCRIPT = 0x20000;
    private const uint PFM_NUMBERING = 0x20, PFM_ALIGNMENT = 0x8;

    // Native CHARFORMAT2A / PARAFORMAT2 layouts (as marshalled by the application's struct definitions).
    private const int CfMask = 4, CfEffects = 8, CfHeight = 12, CfColor = 20, CfFace = 26, CfWeight = 58;
    private const int PfMask = 4, PfNumbering = 8, PfAlignment = 24;

    internal override IntPtr OnBridgedMessage(int msg, IntPtr wParam, IntPtr lParam)
    {
        switch (msg)
        {
            case EM_GETCHARFORMAT:
                WriteCharFormat(lParam, ((int)wParam & SCF_SELECTION) != 0 ? CurrentFormat : _default);
                return IntPtr.Zero;
            case EM_SETCHARFORMAT:
            {
                int scope = (int)wParam;
                if ((scope & SCF_ALL) != 0)
                {
                    for (int i = 0; i < _fmt.Count; i++) _fmt[i] = ReadCharFormat(lParam, _fmt[i]);
                    _default = ReadCharFormat(lParam, _default);
                    PostRebuild();
                }
                else if ((scope & (SCF_SELECTION | SCF_WORD)) != 0)
                {
                    ApplyToSelection(f => ReadCharFormat(lParam, f));
                }
                else
                {
                    _default = ReadCharFormat(lParam, _default);
                }
                return 1;
            }
            case EM_GETPARAFORMAT:
            {
                RichParaFormat p = _selStart < _para.Count ? _para[_selStart] : _insertPara;
                Marshal.WriteInt32(lParam, PfMask, unchecked((int)(PFM_NUMBERING | PFM_ALIGNMENT)));
                Marshal.WriteInt16(lParam, PfNumbering, (short)(p.Bullet ? 1 : 0));
                Marshal.WriteInt16(lParam, PfAlignment, (short)(p.Alignment switch { HorizontalAlignment.Right => 2, HorizontalAlignment.Center => 3, _ => 1 }));
                return IntPtr.Zero;
            }
            case EM_SETPARAFORMAT:
            {
                uint mask = (uint)Marshal.ReadInt32(lParam, PfMask);
                short numbering = Marshal.ReadInt16(lParam, PfNumbering), align = Marshal.ReadInt16(lParam, PfAlignment);
                ApplyToParagraphs(p => p with
                {
                    Bullet = (mask & PFM_NUMBERING) != 0 ? numbering != 0 : p.Bullet,
                    Alignment = (mask & PFM_ALIGNMENT) != 0 ? align switch { 2 => HorizontalAlignment.Right, 3 => HorizontalAlignment.Center, _ => HorizontalAlignment.Left } : p.Alignment,
                });
                return 1;
            }
            case EM_SETEVENTMASK:
            {
                int old = _eventMask;
                _eventMask = (int)lParam;
                return old;
            }
            case EM_GETEVENTMASK:
                return _eventMask;
            case EM_GETSCROLLPOS:
                Marshal.WriteInt32(lParam, 0, 0);
                Marshal.WriteInt32(lParam, 4, 0);
                return 1;
            case EM_SETSCROLLPOS:
                return 1;
            case WM_SETREDRAW:
                if (wParam != IntPtr.Zero) PostRebuild();
                return IntPtr.Zero;
        }
        return IntPtr.Zero;
    }

    private void WriteCharFormat(IntPtr p, RichCharFormat f)
    {
        uint effects = (f.Bold ? CFM_BOLD : 0) | (f.Italic ? CFM_ITALIC : 0) | (f.Underline ? CFM_UNDERLINE : 0) | (f.Strikeout ? CFM_STRIKEOUT : 0)
            | (f.Link ? CFM_LINK : 0) | (f.Hidden ? CFM_HIDDEN : 0) | (f.Subscript ? CFE_SUBSCRIPT : 0) | (f.Superscript ? CFE_SUPERSCRIPT : 0)
            | (f.Color is null ? CFE_AUTOCOLOR : 0);
        uint mask = CFM_BOLD | CFM_ITALIC | CFM_UNDERLINE | CFM_STRIKEOUT | CFM_LINK | CFM_HIDDEN | CFM_SUBSCRIPT | CFM_WEIGHT | CFM_FACE | CFM_COLOR | CFM_SIZE;
        Marshal.WriteInt32(p, CfMask, unchecked((int)mask));
        Marshal.WriteInt32(p, CfEffects, unchecked((int)effects));
        Marshal.WriteInt32(p, CfHeight, (int)Math.Round((f.SizePoints ?? Font.SizeInPoints) * 20));
        Color c = f.Color ?? ForeColor;
        Marshal.WriteInt32(p, CfColor, c.R | (c.G << 8) | (c.B << 16));
        byte[] face = new byte[32];
        Encoding.ASCII.GetBytes(f.Face ?? Font.FontFamily.Name, 0, Math.Min(31, (f.Face ?? Font.FontFamily.Name).Length), face, 0);
        Marshal.Copy(face, 0, p + CfFace, 32);
        Marshal.WriteInt16(p, CfWeight, (short)(f.Bold ? 700 : 400));
    }

    private RichCharFormat ReadCharFormat(IntPtr p, RichCharFormat f)
    {
        uint mask = (uint)Marshal.ReadInt32(p, CfMask), effects = (uint)Marshal.ReadInt32(p, CfEffects);
        bool Flag(uint m, bool current) => (mask & m) != 0 ? (effects & m) != 0 : current;
        f = f with
        {
            Bold = Flag(CFM_BOLD, f.Bold),
            Italic = Flag(CFM_ITALIC, f.Italic),
            Underline = Flag(CFM_UNDERLINE, f.Underline),
            Strikeout = Flag(CFM_STRIKEOUT, f.Strikeout),
            Link = Flag(CFM_LINK, f.Link),
            Hidden = Flag(CFM_HIDDEN, f.Hidden),
        };
        if ((mask & CFM_WEIGHT) != 0 && (mask & CFM_BOLD) == 0) f = f with { Bold = Marshal.ReadInt16(p, CfWeight) >= 600 };
        if ((mask & CFM_SUBSCRIPT) != 0) f = f with { Subscript = (effects & CFE_SUBSCRIPT) != 0, Superscript = (effects & CFE_SUPERSCRIPT) != 0 };
        if ((mask & CFM_COLOR) != 0)
        {
            int cr = Marshal.ReadInt32(p, CfColor);
            f = f with { Color = (effects & CFE_AUTOCOLOR) != 0 ? null : Color.FromArgb(cr & 0xFF, (cr >> 8) & 0xFF, (cr >> 16) & 0xFF) };
        }
        if ((mask & CFM_SIZE) != 0)
        {
            int twips = Marshal.ReadInt32(p, CfHeight);
            f = f with { SizePoints = twips > 0 ? twips / 20f : null };
        }
        if ((mask & CFM_FACE) != 0)
        {
            string face = Marshal.PtrToStringAnsi(p + CfFace) ?? "";
            f = f with { Face = face.Length > 0 ? face : null };
        }
        return f;
    }

    // ---- rendering -----------------------------------------------------------------------------------------

    private void PostRebuild()
    {
        if (_rebuildPosted) return;
        _rebuildPosted = true;
        Avalonia.Threading.Dispatcher.UIThread.Post(() => { _rebuildPosted = false; Rebuild(); }, Avalonia.Threading.DispatcherPriority.Background);
    }

    private static readonly bool s_trace = Environment.GetEnvironmentVariable("GE_SHIM_TRACE_RTB") == "1";
    private static readonly Regex s_url = new(@"\b(https?|ftp|file|mailto):[^\s<>""]+[^\s<>"".,;:)\]]", RegexOptions.Compiled);

    private void Rebuild()
    {
        if (_viewer is null) return;
        _autoLinks = DetectUrls ? s_url.Matches(_text.ToString()).Select(m => (m.Index, m.Length, (string?)m.Value)).ToList() : [];
        bool[] autoLink = new bool[_text.Length];
        foreach ((int s, int l, _) in _autoLinks) for (int i = s; i < s + l; i++) autoLink[i] = true;

        InlineCollection inlines = [];
        List<int> map = [];
        StringBuilder run = new();
        RichCharFormat? runFmt = null;
        bool runLink = false;
        double lineX = 0;
        void Flush()
        {
            if (run.Length == 0) return;
            Run r = CreateRun(run.ToString(), runFmt!.Value, runLink);
            inlines.Add(r);
            lineX += MeasureRun(r);
            run.Clear();
        }
        bool lineStart = true;
        for (int i = 0; i < _text.Length; i++)
        {
            RichCharFormat f = _fmt[i];
            char c = _text[i];
            if (f.Hidden || c == '\r') continue;
            if (lineStart && _para[i].Bullet && c != '\n')
            {
                Flush();
                Run bullet = new("  •  ") { FontWeight = AM.FontWeight.Normal };
                inlines.Add(bullet);
                lineX += MeasureRun(bullet);
                for (int k = 0; k < 5; k++) map.Add(i);
            }
            if (c == '\n')
            {
                Flush();
                inlines.Add(new LineBreak());
                map.Add(i);
                lineStart = true;
                lineX = 0;
                continue;
            }
            if (c == '\t')
            {
                // Tabs advance to the next tab stop (SelectionTabs, then RichEdit's default of every half inch).
                Flush();
                double stop = NextTabStop(lineX);
                inlines.Add(new InlineUIContainer(new AC.Border { Width = Math.Max(1, stop - lineX), Height = 1 }));
                map.Add(i);
                lineX = stop;
                lineStart = false;
                continue;
            }
            lineStart = false;
            bool link = f.Link || autoLink[i];
            if (runFmt != f || runLink != link) { Flush(); runFmt = f; runLink = link; }
            run.Append(c);
            map.Add(i);
        }
        Flush();
        _displayToModel = [.. map];
        _viewer.Inlines = inlines;
        if (s_trace) Console.Error.WriteLine($"[shim-rtb] {Name} size={Size} text={_text.ToString().Replace("\n", "\\n")} bold={_fmt.Count(f => f.Bold)} links={_fmt.Count(f => f.Link)} hidden={_fmt.Count(f => f.Hidden)}");
        ApplyFont(_viewer);
        _viewer.Foreground = new AM.SolidColorBrush(ForeColor.ToAvalonia());
        RaiseContentsResized();
    }

    private double NextTabStop(double x)
    {
        foreach (int t in SelectionTabs.OrderBy(t => t)) if (t > x + 1) return t;
        const double defaultTab = 48;
        return (Math.Floor((x + 1) / defaultTab) + 1) * defaultTab;
    }

    private double MeasureRun(Run r)
    {
        AM.FontFamily family = r.IsSet(TextElement.FontFamilyProperty) ? r.FontFamily : Font.FontFamily.AvaloniaFamily;
        double size = r.IsSet(TextElement.FontSizeProperty) ? r.FontSize : Font.PixelSize;
        AM.Typeface tf = new(family, r.FontStyle, r.FontWeight);
        return new AM.TextFormatting.TextLayout(r.Text ?? "", tf, size, AM.Brushes.Black).WidthIncludingTrailingWhitespace;
    }

    private Run CreateRun(string text, RichCharFormat f, bool link)
    {
        Run r = new(text)
        {
            FontWeight = f.Bold ? AM.FontWeight.Bold : AM.FontWeight.Normal,
            FontStyle = f.Italic ? AM.FontStyle.Italic : AM.FontStyle.Normal,
        };
        AM.TextDecorationCollection deco = [];
        if (f.Underline || link) deco.AddRange(AM.TextDecorations.Underline);
        if (f.Strikeout) deco.AddRange(AM.TextDecorations.Strikethrough);
        if (deco.Count > 0) r.TextDecorations = deco;
        if (link) r.Foreground = new AM.SolidColorBrush(AM.Color.FromRgb(0, 102, 204));
        else if (f.Color is Color c) r.Foreground = new AM.SolidColorBrush(c.ToAvalonia());
        if (f.Face is { Length: > 0 } face) r.FontFamily = new AM.FontFamily(face);
        if (f.SizePoints is float pt) r.FontSize = (f.Subscript || f.Superscript ? 0.7 : 1) * pt * 96 / 72;
        else if (f.Subscript || f.Superscript) r.FontSize = 0.7 * Font.PixelSize;
        if (f.Superscript) r.BaselineAlignment = AM.BaselineAlignment.Superscript;
        else if (f.Subscript) r.BaselineAlignment = AM.BaselineAlignment.Subscript;
        return r;
    }

    /// <summary>WinForms raises ContentsResized (EN_REQUESTRESIZE) with the size the content needs.</summary>
    private void RaiseContentsResized()
    {
        if (_viewer is null) return;
        double width = WordWrap ? Math.Max(1, ClientSize.Width) : double.PositiveInfinity;
        _viewer.Measure(new Avalonia.Size(width, double.PositiveInfinity));
        Avalonia.Size desired = _viewer.DesiredSize;
        Size size = new(WordWrap ? ClientSize.Width : (int)Math.Ceiling(desired.Width) + 2, _text.Length == 0 ? 0 : (int)Math.Ceiling(desired.Height));
        if (size == _lastContentSize) return;
        _lastContentSize = size;
        if (s_trace) Console.Error.WriteLine($"[shim-rtb] {Name} ContentsResized {size}");
        ContentsResized?.Invoke(this, new ContentsResizedEventArgs(new Rectangle(Point.Empty, size)));
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (_viewer is not null && WordWrap && _lastContentSize.Width != ClientSize.Width) PostRebuild();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        _lastContentSize = new Size(-1, -1);
        PostRebuild();
    }

    private (string Text, int Start, int Length)? LinkAt(Avalonia.Point point)
    {
        if (_viewer?.TextLayout is not { } layout) return null;
        AM.TextHitTestResult hit = layout.HitTestPoint(point - new Avalonia.Point(_viewer.Padding.Left, _viewer.Padding.Top));
        if (!hit.IsInside) return null;
        int display = hit.TextPosition;
        if (display < 0 || display >= _displayToModel.Length) return null;
        int index = _displayToModel[display];
        foreach ((int s, int l, string? url) in _autoLinks)
        {
            if (index >= s && index < s + l) return (url!, s, l);
        }
        if (index >= _fmt.Count || !_fmt[index].Link) return null;
        int from = index, to = index + 1;
        while (from > 0 && _fmt[from - 1].Link) from--;
        while (to < _fmt.Count && _fmt[to].Link) to++;
        // WinForms passes the link's text; the click position is reported as LinkStart (GitExtensions resolves the URL from it).
        return (_text.ToString(from, to - from), index, to - from);
    }

    // ---- WinForms surface ----------------------------------------------------------------------------------

    public int[] SelectionTabs { get; set { field = value ?? []; PostRebuild(); } } = [];
    public string UndoActionName => "";
    public string RedoActionName => "";
    public bool DetectUrls { get; set { field = value; PostRebuild(); } } = true;
    public RichTextBoxScrollBars ScrollBars { get; set; } = RichTextBoxScrollBars.Both;
    public float ZoomFactor { get; set; } = 1f;
    public bool AutoWordSelection { get; set; }
    public int BulletIndent { get; set; }
    public bool EnableAutoDragDrop { get; set; }
    public int RightMargin { get; set; }
    public int SelectionIndent { get; set; }
    public int SelectionHangingIndent { get; set; }
    public int SelectionCharOffset { get; set; }
    public bool SelectionProtected { get; set; }
    public int Find(string str) => Text.IndexOf(str, StringComparison.Ordinal);
    public int Find(string str, RichTextBoxFinds options) => Text.IndexOf(str, options.HasFlag(RichTextBoxFinds.MatchCase) ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
    public int Find(string str, int start, RichTextBoxFinds options) => Text.IndexOf(str, Math.Min(start, Text.Length), options.HasFlag(RichTextBoxFinds.MatchCase) ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
    public void LoadFile(string path) => Text = File.ReadAllText(path);
    public void SaveFile(string path) => File.WriteAllText(path, Text);
    public override int GetLineFromCharIndex(int index) => Text[..Math.Clamp(index, 0, Text.Length)].Count(c => c == '\n');
    public event LinkClickedEventHandler? LinkClicked;
    public event EventHandler? SelectionChanged;
    public event ContentsResizedEventHandler? ContentsResized;
    public event EventHandler? VScroll;
    public event EventHandler? HScroll;
    protected virtual void OnLinkClicked(LinkClickedEventArgs e) => LinkClicked?.Invoke(this, e);
    protected virtual void OnSelectionChanged(EventArgs e) => SelectionChanged?.Invoke(this, e);
    protected virtual void OnContentsResized(ContentsResizedEventArgs e) => ContentsResized?.Invoke(this, e);
}
