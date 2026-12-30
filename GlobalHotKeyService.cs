using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Interop;
namespace zidoro;

public sealed class GlobalHotKeyService : IDisposable
{
    private const int HotKeyId = 1;
    private const int WindowHotKeyMessage = 0x0312;
    private const uint ModifierAlt = 0x0001;
    private const uint ModifierControl = 0x0002;
    private const uint VirtualKeyP = 0x50;

    private readonly HwndSource _source;
    private bool _registered;

    public event EventHandler? Pressed;

    public GlobalHotKeyService(HwndSource source)
    {
        _source = source ?? throw new ArgumentNullException(nameof(source));
        _source.AddHook(WindowProcedure);

        if (!RegisterHotKey(_source.Handle, HotKeyId, ModifierControl | ModifierAlt, VirtualKeyP))
        {
            int error = Marshal.GetLastWin32Error();
            _source.RemoveHook(WindowProcedure);
            throw new Win32Exception(error, "Could not register the Ctrl+Alt+P hotkey.");
        }

        _registered = true;
        ApplicationLogger.Information(
            "Global hotkey registered",
            "Ctrl+Alt+P is registered to show the main window.");
    }

    public void Dispose()
    {
        _source.RemoveHook(WindowProcedure);

        if (_registered && !UnregisterHotKey(_source.Handle, HotKeyId))
        {
            ApplicationLogger.Warning(
                "Global hotkey cleanup failed",
                "Could not unregister Ctrl+Alt+P.",
                new Win32Exception(Marshal.GetLastWin32Error()));
        }

        _registered = false;
    }

    private IntPtr WindowProcedure(
        IntPtr windowHandle,
        int message,
        IntPtr wParam,
        IntPtr lParam,
        ref bool handled)
    {
        if (message == WindowHotKeyMessage && wParam.ToInt32() == HotKeyId)
        {
            handled = true;
            Pressed?.Invoke(this, EventArgs.Empty);
        }

        return IntPtr.Zero;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(IntPtr windowHandle, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr windowHandle, int id);
}
