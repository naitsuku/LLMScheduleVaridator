using System.ComponentModel;
using System.Drawing.Imaging;
using AMI = Avalonia.Media.Imaging;

namespace System.Drawing;

/// <summary>Image backed by an Avalonia bitmap.</summary>
[TypeConverter(typeof(ImageConverter))]
public abstract class Image : MarshalByRefObject, ICloneable, IDisposable
{
    static Image() => System.Windows.Forms.Application.EnsureAvalonia();
    private AMI.Bitmap? _avaloniaBitmap;

    /// <summary>The Avalonia bitmap; reading it first replays drawing queued by Graphics.FromImage.</summary>
    internal AMI.Bitmap? AvaloniaBitmap
    {
        get { FlushPendingDrawing(); return _avaloniaBitmap; }
        set => _avaloniaBitmap = value;
    }
    private protected AMI.Bitmap? RawAvaloniaBitmap => _avaloniaBitmap;
    private protected virtual void FlushPendingDrawing() { }
    public abstract Size Size { get; }
    public int Width => Size.Width;
    public int Height => Size.Height;
    public float HorizontalResolution => 96f;
    public float VerticalResolution => 96f;
    public SizeF PhysicalDimension => Size;
    public virtual PixelFormat PixelFormat => PixelFormat.Format32bppArgb;
    public object? Tag { get; set; }
    public int Flags => 0;
    public Guid[] FrameDimensionsList => [FrameDimension.Page.Guid];
    public int GetFrameCount(FrameDimension dimension) => 1;
    public int SelectActiveFrame(FrameDimension dimension, int frameIndex) => 0;
    public ImageFormat RawFormat => ImageFormat.Png;

    public static Image FromStream(Stream stream) => new Bitmap(stream);
    public static Image FromStream(Stream stream, bool useEmbeddedColorManagement) => new Bitmap(stream);
    public static Image FromStream(Stream stream, bool useEmbeddedColorManagement, bool validateImageData) => new Bitmap(stream);
    public static Image FromFile(string filename) => new Bitmap(filename);
    public static Image FromFile(string filename, bool useEmbeddedColorManagement) => new Bitmap(filename);

    public abstract object Clone();
    public void Dispose() { Dispose(true); GC.SuppressFinalize(this); }
    protected virtual void Dispose(bool disposing) { }
    public Image GetThumbnailImage(int thumbWidth, int thumbHeight, GetThumbnailImageAbort? callback, IntPtr callbackData) => new Bitmap(this, thumbWidth, thumbHeight);
    public void Save(string filename) { using FileStream fs = File.Create(filename); Save(fs, ImageFormat.Png); }
    public void Save(string filename, ImageFormat format) => Save(filename);
    public void Save(Stream stream, ImageFormat format) => AvaloniaBitmap?.Save(stream);
    public void RotateFlip(RotateFlipType rotateFlipType) { }
    public delegate bool GetThumbnailImageAbort();
}

public sealed class Bitmap : Image
{
    private Size _size;
    private Color[]? _pixels; // lazily materialised pixel buffer for GetPixel/SetPixel

    public Bitmap(int width, int height) : this(width, height, PixelFormat.Format32bppArgb) { }
    public Bitmap(int width, int height, PixelFormat format)
    {
        _size = new Size(Math.Max(1, width), Math.Max(1, height));
        AvaloniaBitmap = new AMI.WriteableBitmap(new Avalonia.PixelSize(_size.Width, _size.Height), new Avalonia.Vector(96, 96), Avalonia.Platform.PixelFormat.Bgra8888, Avalonia.Platform.AlphaFormat.Premul);
        _hasContent = false; // blank: no need to copy it into the render target
    }
    public Bitmap(int width, int height, Graphics g) : this(width, height) { }
    public Bitmap(Stream stream) { Load(new AMI.Bitmap(stream)); }
    public Bitmap(Stream stream, bool useIcm) : this(stream) { }
    public Bitmap(string filename) { using FileStream fs = File.OpenRead(filename); Load(new AMI.Bitmap(fs)); }
    public Bitmap(string filename, bool useIcm) : this(filename) { }
    public Bitmap(Type type, string resource) : this(type.Assembly.GetManifestResourceStream(type, resource) ?? throw new ArgumentException(resource)) { }
    public Bitmap(Image original) : this(original, original.Width, original.Height) { }
    public Bitmap(Image original, Size newSize) : this(original, newSize.Width, newSize.Height) { }
    public Bitmap(Image original, int width, int height)
    {
        _size = new Size(width, height);
        AvaloniaBitmap = original.AvaloniaBitmap is { } b && (b.PixelSize.Width != width || b.PixelSize.Height != height)
            ? b.CreateScaledBitmap(new Avalonia.PixelSize(Math.Max(1, width), Math.Max(1, height)))
            : original.AvaloniaBitmap;
    }

    internal Bitmap(AMI.Bitmap bitmap) => Load(bitmap);

    private void Load(AMI.Bitmap bitmap)
    {
        AvaloniaBitmap = bitmap;
        _size = new Size(bitmap.PixelSize.Width, bitmap.PixelSize.Height);
    }

    public override Size Size => _size;

    private readonly object _pendingLock = new();
    private List<Action<Avalonia.Media.DrawingContext>>? _pending;

    /// <summary>Queues a drawing operation from Graphics.FromImage (possibly from a background thread).</summary>
    internal void Enqueue(Action<Avalonia.Media.DrawingContext> op)
    {
        lock (_pendingLock) (_pending ??= []).Add(op);
    }

    private protected override void FlushPendingDrawing()
    {
        List<Action<Avalonia.Media.DrawingContext>>? ops;
        lock (_pendingLock)
        {
            if (_pending is null || _pending.Count == 0) return;
            if (!Avalonia.Threading.Dispatcher.UIThread.CheckAccess()) return; // replayed on the next UI-thread read
            ops = _pending;
            _pending = null;
        }
        AMI.RenderTargetBitmap target;
        bool fresh = false;
        if (RawAvaloniaBitmap is AMI.RenderTargetBitmap rtb) target = rtb;
        else
        {
            target = new AMI.RenderTargetBitmap(new Avalonia.PixelSize(_size.Width, _size.Height));
            fresh = true;
        }
        using (Avalonia.Media.DrawingContext ctx = target.CreateDrawingContext(fresh))
        {
            if (fresh && RawAvaloniaBitmap is { } src && _hasContent)
            {
                ctx.DrawImage(src, new Avalonia.Rect(0, 0, _size.Width, _size.Height));
            }
            foreach (Action<Avalonia.Media.DrawingContext> op in ops)
            {
                try { op(ctx); }
                catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
            }
        }
        AvaloniaBitmap = target;
        _hasContent = true;
    }

    private bool _hasContent = true;
    public override object Clone() => new Bitmap(this);
    public Bitmap Clone(Rectangle rect, PixelFormat format) => new(this);
    public static Bitmap FromHicon(IntPtr hicon) => new(16, 16);
    public IntPtr GetHicon() => IntPtr.Zero;
    public IntPtr GetHbitmap() => IntPtr.Zero;
    public void MakeTransparent() { }
    public void MakeTransparent(Color transparentColor) { }
    public void SetResolution(float xDpi, float yDpi) { }
    public Color GetPixel(int x, int y) => (_pixels ??= new Color[_size.Width * _size.Height])[y * _size.Width + x];
    public void SetPixel(int x, int y, Color color) => (_pixels ??= new Color[_size.Width * _size.Height])[y * _size.Width + x] = color;
    public BitmapData LockBits(Rectangle rect, ImageLockMode flags, PixelFormat format) => throw new PlatformNotSupportedException("LockBits is not supported by the Avalonia compatibility layer.");
    public void UnlockBits(BitmapData bitmapdata) { }
}

[TypeConverter(typeof(IconConverter))]
public sealed class Icon : MarshalByRefObject, ICloneable, IDisposable
{
    private readonly Bitmap _bitmap;
    public Icon(Stream stream) { _bitmap = TryDecode(stream); }
    public Icon(Stream stream, int width, int height) : this(stream) { }
    public Icon(Stream stream, Size size) : this(stream) { }
    public Icon(string fileName) : this(File.OpenRead(fileName)) { }
    public Icon(Icon original, Size size) { _bitmap = original._bitmap; }
    public Icon(Icon original, int width, int height) { _bitmap = original._bitmap; }
    public Icon(Type type, string resource) : this(type.Assembly.GetManifestResourceStream(type, resource)!) { }
    private Icon(Bitmap bitmap) { _bitmap = bitmap; }

    private static Bitmap TryDecode(Stream stream)
    {
        try { return new Bitmap(stream); }
        catch { return new Bitmap(16, 16); } // .ico decoding is not supported by Skia for every variant
    }

    public Size Size => _bitmap.Size;
    public int Width => Size.Width;
    public int Height => Size.Height;
    public IntPtr Handle => IntPtr.Zero;
    public Bitmap ToBitmap() => new(_bitmap);
    public static Icon FromHandle(IntPtr handle) => new(new Bitmap(16, 16));
    public static Icon? ExtractAssociatedIcon(string filePath) => null;
    internal static Icon FromBitmap(Bitmap bitmap) => new(bitmap);
    public object Clone() => new Icon(_bitmap);
    public void Dispose() { }
    public void Save(Stream outputStream) => _bitmap.Save(outputStream, ImageFormat.Png);
}

public class ImageConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(byte[]);
    public override object? ConvertFrom(ITypeDescriptorContext? context, System.Globalization.CultureInfo? culture, object value)
        => value is byte[] bytes ? new Bitmap(new MemoryStream(bytes)) : base.ConvertFrom(context, culture, value);
}

public class IconConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(byte[]);
    public override object? ConvertFrom(ITypeDescriptorContext? context, System.Globalization.CultureInfo? culture, object value)
        => value is byte[] bytes ? new Icon(new MemoryStream(bytes)) : base.ConvertFrom(context, culture, value);
}
