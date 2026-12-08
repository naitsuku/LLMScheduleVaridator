using System.Drawing;

namespace Microsoft.WindowsAPICodePack.Taskbar
{

public enum TaskbarProgressBarState { NoProgress = 0, Indeterminate = 1, Normal = 2, Error = 4, Paused = 8 }
public enum JumpListKnownCategoryType { Neither = 0, Recent = 1, Frequent = 2 }

public sealed class TaskbarManager
{
    public static bool IsPlatformSupported => false;
    public static TaskbarManager Instance { get; } = new();
    public string? ApplicationId { get; set; }
    public ThumbnailToolBarManager ThumbnailToolBars { get; } = new();
    public void SetOverlayIcon(Icon? icon, string accessibilityText) { }
    public void SetOverlayIcon(IntPtr windowHandle, Icon? icon, string accessibilityText) { }
    public void SetProgressState(TaskbarProgressBarState state) { }
    public void SetProgressState(TaskbarProgressBarState state, IntPtr windowHandle) { }
    public void SetProgressValue(int currentValue, int maximumValue) { }
    public void SetProgressValue(int currentValue, int maximumValue, IntPtr windowHandle) { }
}

public sealed class ThumbnailToolBarManager
{
    public void AddButtons(IntPtr windowHandle, params ThumbnailToolBarButton[] buttons) { }
}

public sealed class ThumbnailToolBarButton : IDisposable
{
    public ThumbnailToolBarButton(Icon icon, string tooltip) { Icon = icon; Tooltip = tooltip; }
    public Icon Icon { get; set; }
    public string Tooltip { get; set; }
    public bool Enabled { get; set; } = true;
    public bool Visible { get; set; } = true;
    public bool DismissOnClick { get; set; }
    public event EventHandler<ThumbnailButtonClickedEventArgs>? Click;
    public void Dispose() { }
}

public sealed class ThumbnailButtonClickedEventArgs : EventArgs
{
    public IntPtr WindowHandle { get; }
    public ThumbnailToolBarButton? ThumbnailButton { get; }
}

public sealed class JumpList
{
    public static JumpList CreateJumpList() => new();
    public static void AddToRecent(string destination) { }
    public JumpListKnownCategoryType KnownCategoryToDisplay { get; set; }
    public void ClearAllUserTasks() { }
    public void Refresh() { }
}
}

namespace Microsoft.WindowsAPICodePack.Shell
{
    public class ShellException : System.Runtime.InteropServices.ExternalException
    {
        public ShellException() { }
        public ShellException(string message) : base(message) { }
    }
}
