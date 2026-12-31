using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.Win32;

namespace zidoro;

internal static class WindowsThemeService
{
    private const string PersonalizeRegistryPath =
        @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const int DwmwaUseImmersiveDarkModeBefore20H1 = 19;
    private const int DwmwaUseImmersiveDarkMode = 20;

    public static void Attach(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        window.SourceInitialized += (_, _) => ApplyTitleBarTheme(window);

        UserPreferenceChangedEventHandler preferenceChanged = (_, _) =>
        {
            if (!window.Dispatcher.HasShutdownStarted && !window.Dispatcher.HasShutdownFinished)
            {
                window.Dispatcher.BeginInvoke(new Action(() => ApplyTitleBarTheme(window)));
            }
        };
        SystemEvents.UserPreferenceChanged += preferenceChanged;
        window.Closed += (_, _) => SystemEvents.UserPreferenceChanged -= preferenceChanged;
    }

    private static void ApplyTitleBarTheme(Window window)
    {
        object? setting = Registry.GetValue(
            PersonalizeRegistryPath,
            "AppsUseLightTheme",
            null);
        if (setting is not int appsUseLightTheme)
        {
            ApplicationLogger.Warning(
                "Windows title bar theme unavailable",
                "Could not read the Windows AppsUseLightTheme preference.");
            return;
        }

        int useDarkMode = appsUseLightTheme == 0 ? 1 : 0;
        IntPtr windowHandle = new System.Windows.Interop.WindowInteropHelper(window).Handle;
        int result = SetDarkModeAttribute(windowHandle, DwmwaUseImmersiveDarkMode);
        if (result < 0)
        {
            result = SetDarkModeAttribute(windowHandle, DwmwaUseImmersiveDarkModeBefore20H1);
        }

        if (result < 0)
        {
            ApplicationLogger.Warning(
                "Windows title bar theme unavailable",
                $"DWM rejected the requested Windows title bar theme (HRESULT=0x{result:X8}).");
        }

        int SetDarkModeAttribute(IntPtr handle, int attribute) =>
            DwmSetWindowAttribute(
                handle,
                attribute,
                ref useDarkMode,
                sizeof(int));
    }

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd,
        int dwAttribute,
        ref int pvAttribute,
        int cbAttribute);
}
