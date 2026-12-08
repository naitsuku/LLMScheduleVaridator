using System.ComponentModel;
using Avalonia.Layout;
using AC = Avalonia.Controls;
using AM = Avalonia.Media;
using AP = Avalonia.Controls.Primitives;

namespace System.Windows.Forms;

internal static class AlignmentExt
{
    public static Avalonia.Layout.HorizontalAlignment ToH(this ContentAlignment a) => a switch
    {
        ContentAlignment.TopCenter or ContentAlignment.MiddleCenter or ContentAlignment.BottomCenter => Avalonia.Layout.HorizontalAlignment.Center,
        ContentAlignment.TopRight or ContentAlignment.MiddleRight or ContentAlignment.BottomRight => Avalonia.Layout.HorizontalAlignment.Right,
        _ => Avalonia.Layout.HorizontalAlignment.Left,
    };
    public static VerticalAlignment ToV(this ContentAlignment a) => a switch
    {
        ContentAlignment.MiddleLeft or ContentAlignment.MiddleCenter or ContentAlignment.MiddleRight => VerticalAlignment.Center,
        ContentAlignment.BottomLeft or ContentAlignment.BottomCenter or ContentAlignment.BottomRight => VerticalAlignment.Bottom,
        _ => VerticalAlignment.Top,
    };
}

// =====================================================================================================
public class Label : Control
{
    private ContentAlignment _textAlign = ContentAlignment.TopLeft;
    private AC.TextBlock? _tb;
    protected override Size DefaultSize => new(100, 23);
    protected override Padding DefaultMargin => new(3, 0, 3, 0);
    public virtual ContentAlignment TextAlign { get => _textAlign; set { _textAlign = value; UpdateNativeText(); } }
    public bool UseMnemonic { get; set; } = true;
    public bool AutoEllipsis { get; set; }
    public BorderStyle BorderStyle { get; set; }
    public FlatStyle FlatStyle { get; set; }
    public Image? Image { get; set; }
    public ContentAlignment ImageAlign { get; set; } = ContentAlignment.MiddleCenter;
    public int ImageIndex { get; set; } = -1;
    public string ImageKey { get; set; } = "";
    public ImageList? ImageList { get; set; }
    public bool UseCompatibleTextRendering { get; set; }
    public int PreferredWidth => PreferredSize.Width;
    public int PreferredHeight => PreferredSize.Height;
    internal override bool RaisesGenericClick => true;

    public Label() { TabStop = false; SetStyle(ControlStyles.Selectable, false); }

    internal override AC.Control? CreateContentNative()
    {
        _tb = new AC.TextBlock { TextWrapping = AM.TextWrapping.Wrap, TextTrimming = AM.TextTrimming.None };
        return _tb;
    }

    internal string DisplayText => UseMnemonic ? TextMetrics.StripMnemonic(Text) : Text;

    internal override void UpdateNativeText()
    {
        if (_tb is null) return;
        _tb.Text = DisplayText;
        _tb.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch;
        _tb.TextAlignment = _textAlign.ToH() switch { Avalonia.Layout.HorizontalAlignment.Center => AM.TextAlignment.Center, Avalonia.Layout.HorizontalAlignment.Right => AM.TextAlignment.Right, _ => AM.TextAlignment.Left };
        _tb.VerticalAlignment = _textAlign.ToV();
        _tb.Margin = Padding.ToAvalonia();
        _tb.TextTrimming = AutoEllipsis ? AM.TextTrimming.CharacterEllipsis : AM.TextTrimming.None;
    }

    protected override void OnPaddingChanged(EventArgs e) { base.OnPaddingChanged(e); UpdateNativeText(); }

    internal override Size GetPreferredSizeCore(Size proposedSize)
    {
        int maxW = MaximumSize.Width > 0 ? MaximumSize.Width - Padding.Horizontal : 0;
        Size s = TextMetrics.MeasureInt(DisplayText, Font, maxW);
        return new Size(s.Width + Padding.Horizontal, s.Height + Padding.Vertical);
    }
}

public class LinkLabel : Label, IButtonControl
{
    public DialogResult DialogResult { get; set; }
    public void NotifyDefault(bool value) { }
    public void PerformClick() => OnClick(EventArgs.Empty);
    private readonly LinkCollection _links;
    public LinkLabel() { _links = new LinkCollection(this); TabStop = true; Cursor = Cursors.Hand; }
    public Color LinkColor { get; set; } = Color.FromArgb(0, 102, 204);
    public Color ActiveLinkColor { get; set; } = Color.Red;
    public Color VisitedLinkColor { get; set; } = Color.Purple;
    public Color DisabledLinkColor { get; set; } = Color.Gray;
    public LinkBehavior LinkBehavior { get; set; }
    public bool LinkVisited { get; set; }
    public LinkArea LinkArea { get; set; }
    public LinkCollection Links => _links;
    public event LinkLabelLinkClickedEventHandler? LinkClicked;
    protected virtual void OnLinkClicked(LinkLabelLinkClickedEventArgs e) => LinkClicked?.Invoke(this, e);

    internal override void UpdateNativeAppearance()
    {
        base.UpdateNativeAppearance();
        if (ContentNative is AC.TextBlock tb)
        {
            tb.Foreground = new AM.SolidColorBrush((Enabled ? LinkColor : DisabledLinkColor).ToAvalonia());
            tb.TextDecorations = AM.TextDecorations.Underline;
        }
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        OnLinkClicked(new LinkLabelLinkClickedEventArgs(_links.Count > 0 ? _links[0] : new Link(0, Text.Length)));
    }

    public class Link
    {
        public Link() { }
        public Link(int start, int length) { Start = start; Length = length; }
        public Link(int start, int length, object? linkData) : this(start, length) { LinkData = linkData; }
        public int Start { get; set; }
        public int Length { get; set; }
        public object? LinkData { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }
        public bool Enabled { get; set; } = true;
        public bool Visited { get; set; }
        public object? Tag { get; set; }
    }

    public class LinkCollection : List<Link>
    {
        internal LinkCollection(LinkLabel owner) { }
        public Link Add(int start, int length) { Link l = new(start, length); base.Add(l); return l; }
        public Link Add(int start, int length, object? linkData) { Link l = new(start, length, linkData); base.Add(l); return l; }
    }
}

public struct LinkArea
{
    public LinkArea(int start, int length) { Start = start; Length = length; }
    public int Start { get; set; }
    public int Length { get; set; }
    public readonly bool IsEmpty => Start == 0 && Length == 0;
}

// =====================================================================================================
public abstract class ButtonBase : Control
{
    private ContentAlignment _textAlign = ContentAlignment.MiddleCenter;
    protected override Size DefaultSize => new(75, 23);
    public FlatStyle FlatStyle { get; set; } = FlatStyle.Standard;
    public FlatButtonAppearance FlatAppearance { get; } = new();
    public Image? Image { get; set { field = value; UpdateNativeText(); } }
    public ContentAlignment ImageAlign { get; set; } = ContentAlignment.MiddleCenter;
    public int ImageIndex { get; set; } = -1;
    public string ImageKey { get; set; } = "";
    public ImageList? ImageList { get; set; }
    public virtual ContentAlignment TextAlign { get => _textAlign; set { _textAlign = value; UpdateNativeText(); } }
    public TextImageRelation TextImageRelation { get; set; }
    public bool UseMnemonic { get; set; } = true;
    public bool UseVisualStyleBackColor { get; set; } = true;
    public bool UseCompatibleTextRendering { get; set; }
    public bool AutoEllipsis { get; set; }
    public AutoSizeMode AutoSizeMode { get => AutoSizeModeInternal; set => SetAutoSizeMode(value); }
    protected bool IsDefault { get; set; }

    internal AC.ContentControl? Content => ContentNative as AC.ContentControl;

    /// <summary>Builds the button face: optional image + mnemonic-aware text.</summary>
    internal object BuildContent()
    {
        string text = UseMnemonic ? TextMetrics.ToAccessText(Text) : Text;
        AP.AccessText at = new() { Text = text, TextWrapping = AM.TextWrapping.NoWrap, VerticalAlignment = VerticalAlignment.Center };
        if (Image?.AvaloniaBitmap is not { } bmp) return at;
        AC.StackPanel sp = new() { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(new AC.Image { Source = bmp, Width = Image.Width, Height = Image.Height });
        if (!string.IsNullOrEmpty(text)) sp.Children.Add(at);
        return sp;
    }

    internal override void UpdateNativeText()
    {
        if (Content is null) return;
        Content.Content = BuildContent();
        Content.HorizontalContentAlignment = TextAlign.ToH();
        Content.VerticalContentAlignment = TextAlign.ToV();
    }

    public void PerformClick() { if (CanSelect) OnClick(EventArgs.Empty); }
}

public class FlatButtonAppearance
{
    public int BorderSize { get; set; } = 1;
    public Color BorderColor { get; set; }
    public Color MouseOverBackColor { get; set; }
    public Color MouseDownBackColor { get; set; }
    public Color CheckedBackColor { get; set; }
}

public class Button : ButtonBase, IButtonControl
{
    public DialogResult DialogResult { get; set; }
    internal override bool RaisesGenericClick => false;

    internal override AC.Control? CreateContentNative()
    {
        AC.Button b = new() { Padding = new Avalonia.Thickness(4, 1), MinHeight = 0, MinWidth = 0, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch };
        b.Click += (_, _) => OnClick(EventArgs.Empty);
        return b;
    }

    protected override void OnClick(EventArgs e)
    {
        if (DialogResult != DialogResult.None && FindForm() is { } f) f.DialogResult = DialogResult;
        base.OnClick(e);
    }

    public void NotifyDefault(bool value) => IsDefault = value;

    internal override Size GetPreferredSizeCore(Size proposedSize)
    {
        Size t = TextMetrics.MeasureInt(TextMetrics.StripMnemonic(Text), Font);
        int w = t.Width + 16 + (Image is null ? 0 : Image.Width + 4);
        int h = Math.Max(t.Height, Image?.Height ?? 0) + 10;
        // AutoSizeMode.GrowOnly (default) keeps the designer size as minimum.
        return AutoSizeModeInternal == AutoSizeMode.GrowAndShrink ? new Size(w, h) : new Size(Math.Max(w, Width), Math.Max(h, Height));
    }
}

public class CheckBox : ButtonBase
{
    private CheckState _checkState;
    private AC.CheckBox? _cb;
    private bool _syncing;
    public CheckBox() { AutoCheck = true; TextAlign = ContentAlignment.MiddleLeft; }
    protected override Size DefaultSize => new(104, 24);
    public bool AutoCheck { get; set; }
    public bool ThreeState { get; set; }
    public Appearance Appearance { get; set; }
    public ContentAlignment CheckAlign { get; set; } = ContentAlignment.MiddleLeft;
    internal override bool RaisesGenericClick => false;

    public bool Checked { get => _checkState != CheckState.Unchecked; set => CheckState = value ? CheckState.Checked : CheckState.Unchecked; }

    public CheckState CheckState
    {
        get => _checkState;
        set
        {
            if (_checkState == value) return;
            bool wasChecked = Checked;
            _checkState = value;
            SyncNative();
            if (wasChecked != Checked) OnCheckedChanged(EventArgs.Empty);
            OnCheckStateChanged(EventArgs.Empty);
        }
    }

    internal override AC.Control? CreateContentNative()
    {
        _cb = new AC.CheckBox { MinHeight = 0, Padding = new Avalonia.Thickness(4, 0, 0, 0), VerticalAlignment = VerticalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Center };
        _cb.IsCheckedChanged += (_, _) =>
        {
            if (_syncing) return;
            if (!AutoCheck) { SyncNative(); return; }
            CheckState = _cb.IsChecked switch { true => CheckState.Checked, null => CheckState.Indeterminate, _ => CheckState.Unchecked };
            OnClick(EventArgs.Empty);
        };
        SyncNative();
        return _cb;
    }

    private void SyncNative()
    {
        if (_cb is null) return;
        _syncing = true;
        _cb.IsThreeState = ThreeState;
        _cb.IsChecked = _checkState switch { CheckState.Checked => true, CheckState.Indeterminate => null, _ => false };
        _syncing = false;
    }

    internal override void UpdateNativeText()
    {
        base.UpdateNativeText();
        if (_cb is not null) _cb.Margin = Padding.ToAvalonia();
    }

    protected override void OnPaddingChanged(EventArgs e) { base.OnPaddingChanged(e); UpdateNativeText(); }

    internal override Size GetPreferredSizeCore(Size proposedSize)
    {
        Size t = TextMetrics.MeasureInt(TextMetrics.StripMnemonic(Text), Font);
        return new Size(t.Width + 22 + Padding.Horizontal, Math.Max(t.Height, 16) + 4 + Padding.Vertical);
    }

    protected virtual void OnCheckedChanged(EventArgs e) => CheckedChanged?.Invoke(this, e);
    protected virtual void OnCheckStateChanged(EventArgs e) => CheckStateChanged?.Invoke(this, e);
    public event EventHandler? CheckedChanged;
    public event EventHandler? CheckStateChanged;
    public event EventHandler? AppearanceChanged;
}

public class RadioButton : ButtonBase
{
    private bool _checked;
    private AC.RadioButton? _rb;
    private bool _syncing;
    public RadioButton() { AutoCheck = true; TextAlign = ContentAlignment.MiddleLeft; }
    protected override Size DefaultSize => new(104, 24);
    public bool AutoCheck { get; set; }
    public Appearance Appearance { get; set; }
    public ContentAlignment CheckAlign { get; set; } = ContentAlignment.MiddleLeft;
    internal override bool RaisesGenericClick => false;

    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value) return;
            _checked = value;
            if (_rb is not null) { _syncing = true; _rb.IsChecked = value; _syncing = false; }
            if (value && AutoCheck && Parent is not null)
            {
                foreach (Control c in Parent.Controls) if (c is RadioButton r && r != this && r.AutoCheck) r.Checked = false;
            }
            OnCheckedChanged(EventArgs.Empty);
        }
    }

    internal override AC.Control? CreateContentNative()
    {
        // Grouping is handled by the shim (WinForms groups by parent), so every native radio gets a unique group.
        _rb = new AC.RadioButton { MinHeight = 0, GroupName = Guid.NewGuid().ToString(), IsChecked = _checked, VerticalAlignment = VerticalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Center, Padding = new Avalonia.Thickness(4, 0, 0, 0) };
        _rb.IsCheckedChanged += (_, _) =>
        {
            if (_syncing) return;
            if (_rb.IsChecked == true) { Checked = true; OnClick(EventArgs.Empty); }
            else if (_checked) { _syncing = true; _rb.IsChecked = true; _syncing = false; }
        };
        return _rb;
    }

    internal override Size GetPreferredSizeCore(Size proposedSize)
    {
        Size t = TextMetrics.MeasureInt(TextMetrics.StripMnemonic(Text), Font);
        return new Size(t.Width + 22 + Padding.Horizontal, Math.Max(t.Height, 16) + 4 + Padding.Vertical);
    }

    protected virtual void OnCheckedChanged(EventArgs e) => CheckedChanged?.Invoke(this, e);
    public event EventHandler? CheckedChanged;
}

// =====================================================================================================
public abstract class TextBoxBase : Control
{
    private bool _readOnly;
    private bool _multiline;
    private BorderStyle _borderStyle = BorderStyle.Fixed3D;
    private bool _syncing;
    private int _maxLength = 32767;
    protected override Size DefaultSize => new(100, 23);
    internal AC.TextBox? Box => ContentNative as AC.TextBox;

    public virtual bool ReadOnly { get => _readOnly; set { _readOnly = value; if (Box is not null) Box.IsReadOnly = value; ReadOnlyChanged?.Invoke(this, EventArgs.Empty); } }
    public virtual bool Multiline { get => _multiline; set { _multiline = value; if (Box is not null) ConfigureBox(Box); } }
    public BorderStyle BorderStyle { get => _borderStyle; set { _borderStyle = value; if (Box is not null) ConfigureBox(Box); } }
    public virtual int MaxLength { get => _maxLength; set { _maxLength = value; if (Box is not null) Box.MaxLength = value; } }
    public bool WordWrap { get; set; } = true;
    public bool AcceptsTab { get; set; }
    public bool HideSelection { get; set; } = true;
    public bool ShortcutsEnabled { get; set; } = true;
    public bool Modified { get; set; }
    public string[] Lines { get => Text.Split('\n').Select(l => l.TrimEnd('\r')).ToArray(); set => Text = string.Join(Environment.NewLine, value); }
    public int TextLength => Text.Length;
    public bool CanUndo => Box?.CanUndo ?? false;
    public virtual int SelectionStart { get => Box is null ? 0 : Math.Min(Box.SelectionStart, Box.SelectionEnd); set { if (Box is not null) { Box.SelectionStart = value; Box.SelectionEnd = value; } } }
    public virtual int SelectionLength { get => Box is null ? 0 : Math.Abs(Box.SelectionEnd - Box.SelectionStart); set { if (Box is not null) Box.SelectionEnd = Box.SelectionStart + value; } }
    public virtual string SelectedText { get => Box?.SelectedText ?? ""; set { if (Box is not null) Box.SelectedText = value; } }
    public int PreferredHeight => Font.Height + 7;

    internal override AC.Control? CreateContentNative()
    {
        AC.TextBox box = new() { Text = Text, IsReadOnly = _readOnly, MaxLength = _maxLength, MinHeight = 0, MinWidth = 0, Padding = new Avalonia.Thickness(3, 2) };
        ConfigureBox(box);
        box.TextChanged += (_, _) =>
        {
            if (_syncing) return;
            _syncing = true;
            base.Text = box.Text ?? "";
            Modified = true;
            _syncing = false;
        };
        return box;
    }

    private void ConfigureBox(AC.TextBox box)
    {
        box.AcceptsReturn = _multiline && this is not TextBox { AcceptsReturn: false } || this is RichTextBox;
        box.TextWrapping = _multiline && WordWrap ? AM.TextWrapping.Wrap : AM.TextWrapping.NoWrap;
        box.VerticalContentAlignment = _multiline ? VerticalAlignment.Top : VerticalAlignment.Center;
        box.BorderThickness = new Avalonia.Thickness(_borderStyle == BorderStyle.None ? 0 : 1);
        if (_borderStyle == BorderStyle.None) { box.Padding = new Avalonia.Thickness(0); box.Background = AM.Brushes.Transparent; }
    }

    public override string Text
    {
        get => base.Text;
        set
        {
            base.Text = value;
            if (Box is not null && !_syncing && Box.Text != value) { _syncing = true; Box.Text = value; _syncing = false; }
        }
    }

    internal override bool WantsKey(Keys keyData) => (keyData & Keys.KeyCode) == Keys.Enter && Multiline && Box?.AcceptsReturn == true || base.WantsKey(keyData);

    public void AppendText(string? text) => Text += text;
    public void Clear() => Text = "";
    public void ClearUndo() { }
    public void Copy() => Box?.Copy();
    public void Cut() => Box?.Cut();
    public void Paste() => Box?.Paste();
    public void Paste(string? text) => SelectedText = text ?? "";
    // Non-public WinForms members that GitExtensions invokes via reflection.
    internal void SetSelectedTextInternal(string? text, bool clearUndo) => SelectedText = text ?? "";
    public void Undo() => Box?.Undo();
    public void SelectAll() => Box?.SelectAll();
    public void Select(int start, int length) { SelectionStart = start; SelectionLength = length; }
    public void DeselectAll() => SelectionLength = 0;
    public void ScrollToCaret() { }
    public virtual int GetLineFromCharIndex(int index) => Text[..Math.Min(index, Text.Length)].Count(c => c == '\n');
    public int GetFirstCharIndexFromLine(int lineNumber) { int idx = 0; for (int i = 0; i < lineNumber; i++) { idx = Text.IndexOf('\n', idx) + 1; if (idx == 0) return -1; } return idx; }
    public int GetFirstCharIndexOfCurrentLine() => GetFirstCharIndexFromLine(GetLineFromCharIndex(SelectionStart));
    public virtual Point GetPositionFromCharIndex(int index) => Point.Empty;
    public virtual int GetCharIndexFromPosition(Point pt) => 0;

    internal override Size GetPreferredSizeCore(Size proposedSize) => new(Width, Multiline ? Height : Font.Height + 7);

    public event EventHandler? ReadOnlyChanged;
    public event EventHandler? MultilineChanged;
    public event EventHandler? ModifiedChanged;
}

public class TextBox : TextBoxBase
{
    public bool AcceptsReturn { get; set; }
    public char PasswordChar { get; set { field = value; if (Box is not null) Box.PasswordChar = value; } }
    public bool UseSystemPasswordChar { get; set { field = value; if (Box is not null) Box.PasswordChar = value ? '●' : '\0'; } }
    public CharacterCasing CharacterCasing { get; set; }
    public ScrollBars ScrollBars { get; set; }
    public HorizontalAlignment TextAlign { get; set; }
    public string PlaceholderText { get; set { field = value; if (Box is not null) Box.PlaceholderText = value; } } = "";
    public AutoCompleteMode AutoCompleteMode { get; set; }
    public AutoCompleteSource AutoCompleteSource { get; set; }
    public AutoCompleteStringCollection AutoCompleteCustomSource { get; set; } = [];

    internal override void OnNativeCreated()
    {
        if (Box is null) return;
        Box.PasswordChar = UseSystemPasswordChar ? '●' : PasswordChar;
        Box.PlaceholderText = PlaceholderText;
    }
}

public class AutoCompleteStringCollection : List<string>
{
    public void AddRange(string[] value) => base.AddRange(value);
}

public class MaskedTextBox : TextBox
{
    public string Mask { get; set; } = "";
}
