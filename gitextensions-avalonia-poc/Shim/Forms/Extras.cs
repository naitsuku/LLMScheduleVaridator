using System.ComponentModel;
using AC = Avalonia.Controls;

namespace System.Windows.Forms;

/// <summary>Minimal BindingSource: forwards the list of its data source.</summary>
public class BindingSource : Component, IList, ISupportInitialize, ICancelAddNew
{
    public BindingSource() { }
    public BindingSource(IContainer container) { container.Add(this); }
    public BindingSource(object? dataSource, string dataMember) { DataSource = dataSource; DataMember = dataMember; }
    public object? DataSource { get; set { field = value; ListChanged?.Invoke(this, new ListChangedEventArgs(ListChangedType.Reset, -1)); } }
    public string DataMember { get; set; } = "";
    public string? Filter { get; set; }
    public string? Sort { get; set; }
    public bool RaiseListChangedEvents { get; set; } = true;
    public int Position { get; set; }
    public object? Current => Position >= 0 && Position < Count ? List[Position] : null;
    public IList List => DataSource switch
    {
        IList l => l,
        IListSource ls => ls.GetList(),
        IEnumerable e => e.Cast<object>().ToList(),
        _ => Array.Empty<object>(),
    };
    public event ListChangedEventHandler? ListChanged;
    public event EventHandler? CurrentChanged;
    public void BeginInit() { }
    public void EndInit() { }
    public void EndEdit() { }
    public void CancelEdit() { }
    public void ResetBindings(bool metadataChanged) => ListChanged?.Invoke(this, new ListChangedEventArgs(ListChangedType.Reset, -1));
    public void CancelNew(int itemIndex) { }
    public void EndNew(int itemIndex) { }
    public int Count => List.Count;
    public bool IsReadOnly => List.IsReadOnly;
    public bool IsFixedSize => List.IsFixedSize;
    public bool IsSynchronized => false;
    public object SyncRoot => this;
    public object? this[int index] { get => List[index]; set => List[index] = value; }
    public int Add(object? value) => List.Add(value);
    public void Clear() => List.Clear();
    public bool Contains(object? value) => List.Contains(value);
    public int IndexOf(object? value) => List.IndexOf(value);
    public void Insert(int index, object? value) => List.Insert(index, value);
    public void Remove(object? value) => List.Remove(value);
    public void RemoveAt(int index) => List.RemoveAt(index);
    public void CopyTo(Array array, int index) => List.CopyTo(array, index);
    public IEnumerator GetEnumerator() => List.GetEnumerator();
}

public class ToolStripPanel : ContainerControl
{
    public ToolStripPanel() { Dock = DockStyle.Top; AutoSize = true; }
    public Orientation Orientation { get; set; }
    public Padding RowMargin { get; set; }
    public bool Locked { get; set; }

    // As in WinForms, a panel docked left/right stacks its strips vertically.
    private bool IsVertical => Dock is DockStyle.Left or DockStyle.Right || (Dock is not (DockStyle.Top or DockStyle.Bottom) && Orientation == Orientation.Vertical);

    internal override Size GetPreferredSizeCore(Size proposedSize)
    {
        // Auto-sized to the strips it holds across the docking edge (0 when empty), full length along it.
        int thickness = 0;
        foreach (Control c in Controls) if (c.VisibleSelf) thickness = Math.Max(thickness, IsVertical ? c.Width : c.Height);
        return IsVertical ? new Size(thickness, proposedSize.Height) : new Size(proposedSize.Width, thickness);
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        // ToolStrips are laid out in one row (one column when vertical).
        int pos = 0;
        for (int i = Controls.Count - 1; i >= 0; i--)
        {
            Control c = Controls[i];
            if (!c.VisibleSelf) continue;
            if (IsVertical) { c.SetBounds(0, pos, c.Width, c.Height); pos += c.Height; }
            else { c.SetBounds(pos, 0, c.Width, c.Height); pos += c.Width; }
        }
    }
}

public class ToolStripContentPanel : Panel { }

public class ToolStripContainer : ContainerControl
{
    public ToolStripContainer()
    {
        ContentPanel = new ToolStripContentPanel { Dock = DockStyle.Fill };
        TopToolStripPanel = new ToolStripPanel { Dock = DockStyle.Top };
        BottomToolStripPanel = new ToolStripPanel { Dock = DockStyle.Bottom };
        LeftToolStripPanel = new ToolStripPanel { Dock = DockStyle.Left, Orientation = Orientation.Vertical };
        RightToolStripPanel = new ToolStripPanel { Dock = DockStyle.Right, Orientation = Orientation.Vertical };
        Controls.Add(ContentPanel);
        Controls.Add(LeftToolStripPanel);
        Controls.Add(RightToolStripPanel);
        Controls.Add(TopToolStripPanel);
        Controls.Add(BottomToolStripPanel);
    }
    public ToolStripContentPanel ContentPanel { get; }
    public ToolStripPanel TopToolStripPanel { get; }
    public ToolStripPanel BottomToolStripPanel { get; }
    public ToolStripPanel LeftToolStripPanel { get; }
    public ToolStripPanel RightToolStripPanel { get; }
    public bool TopToolStripPanelVisible { get => TopToolStripPanel.Visible; set => TopToolStripPanel.Visible = value; }
    public bool BottomToolStripPanelVisible { get => BottomToolStripPanel.Visible; set => BottomToolStripPanel.Visible = value; }
    public bool LeftToolStripPanelVisible { get => LeftToolStripPanel.Visible; set => LeftToolStripPanel.Visible = value; }
    public bool RightToolStripPanelVisible { get => RightToolStripPanel.Visible; set => RightToolStripPanel.Visible = value; }
}

public class ToolStripProgressBar : ToolStripControlHost
{
    public ToolStripProgressBar() : base(new ProgressBar()) { }
    public ToolStripProgressBar(string name) : this() { Name = name; }
    public ProgressBar ProgressBar => (ProgressBar)Control;
    public int Minimum { get => ProgressBar.Minimum; set => ProgressBar.Minimum = value; }
    public int Maximum { get => ProgressBar.Maximum; set => ProgressBar.Maximum = value; }
    public int Value { get => ProgressBar.Value; set => ProgressBar.Value = value; }
    public int Step { get => ProgressBar.Step; set => ProgressBar.Step = value; }
    public ProgressBarStyle Style { get => ProgressBar.Style; set => ProgressBar.Style = value; }
    public int MarqueeAnimationSpeed { get => ProgressBar.MarqueeAnimationSpeed; set => ProgressBar.MarqueeAnimationSpeed = value; }
    public void PerformStep() => ProgressBar.PerformStep();
    public void Increment(int value) => ProgressBar.Increment(value);
}

public class DateTimePicker : Control
{
    private DateTime _value = DateTime.Now;
    private bool _syncing;
    protected override Size DefaultSize => new(200, 23);
    public DateTime Value
    {
        get => _value;
        set
        {
            if (_value == value) return;
            _value = value;
            if (ContentNative is AC.CalendarDatePicker p) { _syncing = true; p.SelectedDate = value; _syncing = false; }
            OnValueChanged(EventArgs.Empty);
        }
    }
    public DateTime MinDate { get; set; } = new(1753, 1, 1);
    public DateTime MaxDate { get; set; } = new(9998, 12, 31);
    public DateTimePickerFormat Format { get; set; } = DateTimePickerFormat.Long;
    public string? CustomFormat { get; set; }
    public bool ShowCheckBox { get; set; }
    public bool ShowUpDown { get; set; }
    public bool Checked { get; set; } = true;
    public event EventHandler? ValueChanged;
    protected virtual void OnValueChanged(EventArgs e) => ValueChanged?.Invoke(this, e);
    internal override AC.Control? CreateContentNative()
    {
        AC.CalendarDatePicker p = new() { SelectedDate = _value, MinHeight = 0 };
        p.SelectedDateChanged += (_, _) => { if (!_syncing && p.SelectedDate is { } d) Value = d; };
        return p;
    }
}

/// <summary>Placeholder for the IE-based WebBrowser control: it shows the URL it would navigate to.</summary>
public class WebBrowser : Control
{
    protected override Size DefaultSize => new(250, 250);
    public Uri? Url { get; set; }
    public HtmlDocument? Document => Url is null ? null : new HtmlDocument(Url);
    public string? DocumentText { get; set; }
    public bool ScriptErrorsSuppressed { get; set; }
    public bool IsWebBrowserContextMenuEnabled { get; set; } = true;
    public bool AllowWebBrowserDrop { get; set; } = true;
    public bool WebBrowserShortcutsEnabled { get; set; } = true;
    public event WebBrowserNavigatedEventHandler? Navigated;
    public event WebBrowserNavigatingEventHandler? Navigating;
    public event WebBrowserDocumentCompletedEventHandler? DocumentCompleted;
    public void Navigate(string urlString) => Navigate(new Uri(urlString));
    public void Navigate(Uri url)
    {
        Url = url;
        Text = url.ToString();
        if (ContentNative is AC.TextBlock tb) tb.Text = "Web content is not supported: " + url;
        Navigated?.Invoke(this, new WebBrowserNavigatedEventArgs(url));
        DocumentCompleted?.Invoke(this, new WebBrowserDocumentCompletedEventArgs(url));
    }
    public void Stop() { }
    public void Refresh(WebBrowserRefreshOption opt) { }
    internal override AC.Control? CreateContentNative() => new AC.TextBlock { Text = "Web content is not supported", Margin = new Avalonia.Thickness(8) };
}


public sealed class HtmlDocument
{
    internal HtmlDocument(Uri url) { Url = url; }
    public Uri Url { get; }
    public string Title => "";
    public HtmlElement? Body => null;
    public HtmlWindow? Window => null;
    public void Write(string text) { }
    public HtmlElementCollection GetElementsByTagName(string tagName) => new();
}

public sealed class HtmlElementCollection : IEnumerable
{
    public int Count => 0;
    public HtmlElement this[int index] => throw new ArgumentOutOfRangeException(nameof(index));
    public IEnumerator GetEnumerator() => Array.Empty<HtmlElement>().GetEnumerator();
}

public sealed class HtmlWindow
{
    public void ScrollTo(int x, int y) { }
    public void ScrollTo(Point point) { }
}

public sealed class HtmlElement
{
    public Rectangle ScrollRectangle => Rectangle.Empty;
    public int ScrollTop { get; set; }
    public string GetAttribute(string attributeName) => "";
    public string? InnerText => null;
}

public class WebBrowserNavigatedEventArgs : EventArgs { public WebBrowserNavigatedEventArgs(Uri url) { Url = url; } public Uri Url { get; } }
public class WebBrowserNavigatingEventArgs : CancelEventArgs { public WebBrowserNavigatingEventArgs(Uri url, string? targetFrameName) { Url = url; } public Uri Url { get; } }
public class WebBrowserDocumentCompletedEventArgs : EventArgs { public WebBrowserDocumentCompletedEventArgs(Uri url) { Url = url; } public Uri Url { get; } }
public delegate void WebBrowserNavigatedEventHandler(object sender, WebBrowserNavigatedEventArgs e);
public delegate void WebBrowserNavigatingEventHandler(object sender, WebBrowserNavigatingEventArgs e);
public delegate void WebBrowserDocumentCompletedEventHandler(object sender, WebBrowserDocumentCompletedEventArgs e);

/// <summary>Window subclassing is not available; messages are never delivered.</summary>
public class NativeWindow : MarshalByRefObject, IWin32Window
{
    public IntPtr Handle { get; private set; }
    public void AssignHandle(IntPtr handle) => Handle = handle;
    public void ReleaseHandle() => Handle = IntPtr.Zero;
    public virtual void CreateHandle(CreateParams cp) { }
    public virtual void DestroyHandle() { }
    protected virtual void WndProc(ref Message m) { }
    public void DefWndProc(ref Message m) { }
}

public class HelpProvider : Component
{
    public string? HelpNamespace { get; set; }
    public object? Tag { get; set; }
    public virtual void SetShowHelp(Control ctl, bool value) { }
    public virtual bool GetShowHelp(Control ctl) => false;
    public virtual void SetHelpString(Control ctl, string? helpString) { }
    public virtual string? GetHelpString(Control ctl) => null;
    public virtual void SetHelpKeyword(Control ctl, string? keyword) { }
    public virtual void SetHelpNavigator(Control ctl, HelpNavigator navigator) { }
}

public class ImageKeyConverter : StringConverter { }
