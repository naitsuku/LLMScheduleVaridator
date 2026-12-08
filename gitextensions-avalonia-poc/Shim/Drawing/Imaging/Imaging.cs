namespace System.Drawing.Imaging;

public sealed class ImageFormat
{
    private ImageFormat(Guid guid) { Guid = guid; }
    public Guid Guid { get; }
    public static ImageFormat Png { get; } = new(new Guid("b96b3caf-0728-11d3-9d7b-0000f81ef32e"));
    public static ImageFormat Bmp { get; } = new(new Guid("b96b3cab-0728-11d3-9d7b-0000f81ef32e"));
    public static ImageFormat Jpeg { get; } = new(new Guid("b96b3cae-0728-11d3-9d7b-0000f81ef32e"));
    public static ImageFormat Gif { get; } = new(new Guid("b96b3cb0-0728-11d3-9d7b-0000f81ef32e"));
    public static ImageFormat Icon { get; } = new(new Guid("b96b3cb5-0728-11d3-9d7b-0000f81ef32e"));
}

public sealed class BitmapData
{
    public int Width { get; set; }
    public int Height { get; set; }
    public int Stride { get; set; }
    public PixelFormat PixelFormat { get; set; }
    public IntPtr Scan0 { get; set; }
}

public sealed class ColorMatrix
{
    public ColorMatrix() { }
    public ColorMatrix(float[][] newColorMatrix) { }
    public float this[int row, int column] { get => 0; set { } }
}

public sealed class ImageAttributes : IDisposable
{
    public void SetColorMatrix(ColorMatrix newColorMatrix) { }
    public void SetColorMatrix(ColorMatrix newColorMatrix, ColorMatrixFlag mode, ColorAdjustType type) { }
    public void Dispose() { }
}

public sealed class FrameDimension
{
    public FrameDimension(Guid guid) { Guid = guid; }
    public Guid Guid { get; }
    public static FrameDimension Time { get; } = new(new Guid("6aedbd6d-3fb5-418a-83a6-7f45229dc872"));
    public static FrameDimension Resolution { get; } = new(new Guid("84236f7b-3bd3-428f-8dab-4ea1439ca315"));
    public static FrameDimension Page { get; } = new(new Guid("7462dc86-6180-4c7e-8e3f-ee7333a7a483"));
}
