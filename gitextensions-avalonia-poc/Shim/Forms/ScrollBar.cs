using AC = Avalonia.Controls;
using AP = Avalonia.Controls.Primitives;

namespace System.Windows.Forms;

public abstract class ScrollBar : Control
{
    private int _value, _min, _max = 100, _small = 1, _large = 10;
    private bool _syncing;
    protected ScrollBar() { TabStop = false; }
    internal abstract Avalonia.Layout.Orientation Orientation { get; }
    public int Minimum { get => _min; set { _min = value; Sync(); } }
    public int Maximum { get => _max; set { _max = value; Sync(); } }
    public int SmallChange { get => _small; set { _small = value; Sync(); } }
    public int LargeChange { get => _large; set { _large = value; Sync(); } }
    public int Value
    {
        get => _value;
        set
        {
            if (_value == value) return;
            _value = value;
            Sync();
            OnValueChanged(EventArgs.Empty);
        }
    }
    public event EventHandler? ValueChanged;
    public event ScrollEventHandler? Scroll;
    protected virtual void OnValueChanged(EventArgs e) => ValueChanged?.Invoke(this, e);
    protected virtual void OnScroll(ScrollEventArgs se) => Scroll?.Invoke(this, se);

    private void Sync()
    {
        if (ContentNative is not AP.ScrollBar sb) return;
        _syncing = true;
        // WinForms: the reachable maximum is Maximum - LargeChange + 1; the thumb covers LargeChange.
        sb.Minimum = _min;
        sb.Maximum = Math.Max(_min, _max - _large + 1);
        sb.ViewportSize = _large;
        sb.SmallChange = _small;
        sb.LargeChange = _large;
        sb.Value = _value;
        _syncing = false;
    }

    internal override AC.Control? CreateContentNative()
    {
        var sb = new AP.ScrollBar { Orientation = Orientation, AllowAutoHide = false, Visibility = AP.ScrollBarVisibility.Visible };
        sb.ValueChanged += (_, e) =>
        {
            if (_syncing) return;
            int old = _value;
            Value = (int)Math.Round(e.NewValue);
            OnScroll(new ScrollEventArgs(ScrollEventType.ThumbTrack, old, _value, Orientation == Avalonia.Layout.Orientation.Vertical ? ScrollOrientation.VerticalScroll : ScrollOrientation.HorizontalScroll));
        };
        ContentNativeCreated(sb);
        return sb;
    }

    private void ContentNativeCreated(AP.ScrollBar sb) => Avalonia.Threading.Dispatcher.UIThread.Post(Sync);
}

public class VScrollBar : ScrollBar
{
    internal override Avalonia.Layout.Orientation Orientation => Avalonia.Layout.Orientation.Vertical;
    protected override Size DefaultSize => new(SystemInformation.VerticalScrollBarWidth, 80);
}

public class HScrollBar : ScrollBar
{
    internal override Avalonia.Layout.Orientation Orientation => Avalonia.Layout.Orientation.Horizontal;
    protected override Size DefaultSize => new(80, SystemInformation.HorizontalScrollBarHeight);
}
