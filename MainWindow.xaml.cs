using System.Windows;
using System.Windows.Threading;

namespace zidoro;

public partial class MainWindow : Window
{
    // Lama hitung mundur. 10 detik agar mudah dicoba.
    // Ganti menjadi TimeSpan.FromMinutes(25) kalau sudah selesai mencoba.
    private static readonly TimeSpan Duration = TimeSpan.FromSeconds(10);

    // Timer WPF yang memanggil Timer_Tick berulang kali (tiap 200 ms).
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(200) };

    private DateTime _endTime;   // kapan hitung mundur harus selesai
    private bool _isRunning;

    public MainWindow()
    {
        InitializeComponent();
        _timer.Tick += Timer_Tick;
        ShowTime(Duration);
    }

    private void ActionButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isRunning)
            Reset();
        else
            Start();
    }

    private void Start()
    {
        // Simpan waktu selesai, bukan menghitung tick satu per satu.
        // Dengan begitu hasilnya tetap akurat walau tick terlambat.
        _endTime = DateTime.UtcNow + Duration;
        _isRunning = true;
        ActionButton.Content = "Reset";
        _timer.Start();
    }

    private void Reset()
    {
        _timer.Stop();
        _isRunning = false;
        ActionButton.Content = "Start";
        ShowTime(Duration);
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        TimeSpan remaining = _endTime - DateTime.UtcNow;

        if (remaining <= TimeSpan.Zero)
        {
            // Waktu habis.
            _timer.Stop();
            _isRunning = false;
            ActionButton.Content = "Start";
            TimeText.Text = "00:00";
            return;
        }

        ShowTime(remaining);
    }

    // Menampilkan waktu dalam format mm:ss.
    // Dibulatkan ke atas agar "00:00" baru muncul saat benar-benar habis.
    private void ShowTime(TimeSpan time)
    {
        int totalSeconds = (int)Math.Ceiling(time.TotalSeconds);
        TimeText.Text = $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
    }
}