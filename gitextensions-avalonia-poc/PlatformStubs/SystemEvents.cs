namespace Microsoft.Win32;

/// <summary>
/// Cross-platform stand-in for Microsoft.Win32.SystemEvents (whose package throws PlatformNotSupportedException
/// outside Windows). Events are raised where a platform equivalent exists; otherwise they never fire.
/// </summary>
public static class SystemEvents
{
    public static event SessionEndingEventHandler? SessionEnding;
    public static event SessionEndedEventHandler? SessionEnded;
    public static event UserPreferenceChangedEventHandler? UserPreferenceChanged;
    public static event EventHandler? DisplaySettingsChanged;
    public static event EventHandler? InstalledFontsChanged;
    public static event PowerModeChangedEventHandler? PowerModeChanged;
    internal static void RaiseSessionEnding() => SessionEnding?.Invoke(null, new SessionEndingEventArgs(SessionEndReasons.Logoff));
}

public enum SessionEndReasons { Logoff = 1, SystemShutdown = 2 }
public enum UserPreferenceCategory { Accessibility = 1, Color = 2, Desktop = 3, General = 4, Icon = 5, Keyboard = 6, Menu = 7, Mouse = 8, Policy = 9, Power = 10, Screensaver = 11, Window = 12, Locale = 13, VisualStyle = 14 }
public enum PowerModes { Resume = 1, StatusChange = 2, Suspend = 3 }
public class SessionEndingEventArgs(SessionEndReasons reason) : EventArgs { public SessionEndReasons Reason { get; } = reason; public bool Cancel { get; set; } }
public class SessionEndedEventArgs(SessionEndReasons reason) : EventArgs { public SessionEndReasons Reason { get; } = reason; }
public class UserPreferenceChangedEventArgs(UserPreferenceCategory category) : EventArgs { public UserPreferenceCategory Category { get; } = category; }
public class PowerModeChangedEventArgs(PowerModes mode) : EventArgs { public PowerModes Mode { get; } = mode; }
public delegate void SessionEndingEventHandler(object sender, SessionEndingEventArgs e);
public delegate void SessionEndedEventHandler(object sender, SessionEndedEventArgs e);
public delegate void UserPreferenceChangedEventHandler(object sender, UserPreferenceChangedEventArgs e);
public delegate void PowerModeChangedEventHandler(object sender, PowerModeChangedEventArgs e);
