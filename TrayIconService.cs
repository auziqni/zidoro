using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace zidoro;

public sealed class TrayIconService : IDisposable
{
    private readonly ContextMenuStrip _contextMenu;
    private readonly NotifyIcon _notifyIcon;
    private Icon _currentIcon;
    private SessionState? _currentState;

    public event EventHandler? OpenRequested;
    public event EventHandler? ExitRequested;

    public TrayIconService()
    {
        _contextMenu = new ContextMenuStrip();
        _contextMenu.Items.Add("Open", null, (_, _) => OpenRequested?.Invoke(this, EventArgs.Empty));
        _contextMenu.Items.Add("Exit", null, (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty));

        _currentIcon = CreateIcon(Color.ForestGreen);
        _notifyIcon = new NotifyIcon
        {
            ContextMenuStrip = _contextMenu,
            Icon = _currentIcon,
            Text = "zidoro - IDLE",
            Visible = true
        };
        _currentState = SessionState.Idle;
        _notifyIcon.MouseClick += NotifyIcon_MouseClick;
    }

    public void SetState(SessionState state)
    {
        if (_currentState == state)
        {
            return;
        }

        Color color = state switch
        {
            SessionState.Idle => Color.ForestGreen,
            SessionState.Focus => Color.Firebrick,
            SessionState.Break => Color.RoyalBlue,
            SessionState.Hyper => Color.MediumPurple,
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, "Unknown session state.")
        };

        Icon nextIcon = CreateIcon(color);
        Icon previousIcon = _currentIcon;
        _currentIcon = nextIcon;
        _currentState = state;
        _notifyIcon.Icon = nextIcon;
        _notifyIcon.Text = $"zidoro - {state.ToString().ToUpperInvariant()}";
        previousIcon.Dispose();

        ApplicationLogger.Information(
            $"Tray icon: {state.ToString().ToUpperInvariant()}",
            "The tray icon color was updated to match the session state.");
    }

    public void ShowNotification(string title, string description)
    {
        try
        {
            _notifyIcon.ShowBalloonTip(5000, title, description, ToolTipIcon.Info);
            SystemSounds.Asterisk.Play();
            ApplicationLogger.Information(
                title,
                $"Windows notification displayed: {description}");
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
        {
            ApplicationLogger.Error(
                "Windows notification failed",
                $"Could not display notification '{title}'.",
                exception);
        }
    }

    public void Dispose()
    {
        _notifyIcon.MouseClick -= NotifyIcon_MouseClick;
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _contextMenu.Dispose();
        _currentIcon.Dispose();
    }

    private void NotifyIcon_MouseClick(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            OpenRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    private static Icon CreateIcon(Color color)
    {
        using var bitmap = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
        using (Graphics graphics = Graphics.FromImage(bitmap))
        using (var brush = new SolidBrush(color))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Color.Transparent);
            graphics.FillEllipse(brush, 2, 2, 28, 28);
        }

        IntPtr iconHandle = bitmap.GetHicon();
        try
        {
            return (Icon)Icon.FromHandle(iconHandle).Clone();
        }
        finally
        {
            DestroyIcon(iconHandle);
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr iconHandle);
}
