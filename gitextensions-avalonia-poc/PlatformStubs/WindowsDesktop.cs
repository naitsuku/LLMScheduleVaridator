// WPF/UIA/designer types that GitExtensions references on Windows-only code paths.

namespace System.Windows.Automation
{
    public enum ExpandCollapseState { Collapsed = 0, Expanded = 1, PartiallyExpanded = 2, LeafNode = 3 }
}

namespace System.Windows.Media.Imaging
{
    public enum BitmapCreateOptions { None = 0, PreservePixelFormat = 1, DelayCreation = 2, IgnoreColorProfile = 4, IgnoreImageCache = 8 }
    public enum BitmapCacheOption { Default = 0, OnDemand = 0, OnLoad = 1, None = 2 }

    public class BitmapFrame { }

    public abstract class BitmapDecoder
    {
        public static BitmapDecoder Create(Stream bitmapStream, BitmapCreateOptions createOptions, BitmapCacheOption cacheOption)
            => throw new PlatformNotSupportedException("WIC is only available on Windows.");
        public abstract IReadOnlyList<BitmapFrame> Frames { get; }
    }

    public abstract class BitmapEncoder
    {
        public IList<BitmapFrame> Frames { get; } = new List<BitmapFrame>();
        public void Save(Stream stream) => throw new PlatformNotSupportedException("WIC is only available on Windows.");
    }

    public sealed class PngBitmapEncoder : BitmapEncoder { }
}

namespace System.ComponentModel.Design
{
    public class MultilineStringEditor : System.Drawing.Design.UITypeEditor { }
}

namespace System.Windows.Forms.Design
{
    public class FileNameEditor : System.Drawing.Design.UITypeEditor
    {
        protected virtual void InitializeDialog(OpenFileDialog openFileDialog) { }
    }
}
