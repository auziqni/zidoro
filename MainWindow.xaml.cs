using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Threading;
namespace zidoro;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly DispatcherTimer _timerJam = new()
    {
        Interval = TimeSpan.FromSeconds(1)
    };

    private readonly string _pathCsv = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "zidoro.csv");

    public MainWindow()
    {
        InitializeComponent();

        UpdateJam();
        _timerJam.Tick += (s, e) => UpdateJam();
        _timerJam.Start();
    }

    private void UpdateJam()
    {
        TeksJam.Text = DateTime.Now.ToString("HH:mm:ss");
    }

    private void Simpan_Click(object sender, RoutedEventArgs e)
    {
        var teks = InputTeks.Text.Trim();
        if (teks.Length == 0) return;

        var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        try
        {
            bool fileBaru = !File.Exists(_pathCsv);
            using var writer = new StreamWriter(_pathCsv, true, new UTF8Encoding(true));

            if (fileBaru) writer.WriteLine("timestamp,teks");
            writer.WriteLine($"{timestamp},{EscapeCsv(teks)}");
        }
        catch (IOException ex)
        {
            MessageBox.Show($"Gagal menyimpan: {ex.Message}");
            return;
        }

        DaftarEntri.Items.Insert(0, $"{timestamp}   {teks}");
        InputTeks.Clear();
        InputTeks.Focus();
    }

    private static string EscapeCsv(string nilai)
    {
        if (nilai.Contains(',') || nilai.Contains('"'))
            return "\"" + nilai.Replace("\"", "\"\"") + "\"";

        return nilai;
    }
}