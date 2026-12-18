using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Threading;

namespace zidoro;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _timerJam = new()
    {
        Interval = TimeSpan.FromSeconds(1)
    };

    private readonly string _pathCsv = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "zidoro_log.csv");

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

    private void ToggleSidebar_Click(object sender, RoutedEventArgs e)
    {
        bool terlihat = Sidebar.Visibility == Visibility.Visible;

        Sidebar.Visibility = terlihat ? Visibility.Collapsed : Visibility.Visible;
        TombolSidebar.Content = terlihat ? "Buka riwayat" : "Tutup riwayat";
    }

    private void Simpan_Click(object sender, RoutedEventArgs e)
    {
        var project = InputProject.Text.Trim();
        var teks = InputTeks.Text.Trim();
        var note = InputNote.Text.Trim();

        if (teks.Length == 0)
        {
            InputTeks.Focus();
            return;
        }

        var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        try
        {
            bool fileBaru = !File.Exists(_pathCsv);
            using var writer = new StreamWriter(_pathCsv, true, new UTF8Encoding(true));

            if (fileBaru) writer.WriteLine("timestamp,project,teks,note");
            writer.WriteLine(
                $"{timestamp},{EscapeCsv(project)},{EscapeCsv(teks)},{EscapeCsv(note)}");
        }
        catch (IOException)
        {
            MessageBox.Show(
                "File CSV sedang dibuka di program lain (mungkin Excel).\n" +
                "Tutup dulu, lalu tekan Simpan lagi. Isi inputmu belum hilang.",
                "Tidak bisa menyimpan");
            return;
        }

        var tampilan = $"{timestamp}\n[{project}] {teks}";
        if (note.Length > 0) tampilan += "\n" + note;
        DaftarEntri.Items.Insert(0, tampilan);

        InputTeks.Clear();
        InputNote.Clear();
        InputTeks.Focus();
    }

    private static string EscapeCsv(string nilai)
    {
        if (nilai.Contains(',') || nilai.Contains('"') ||
            nilai.Contains('\n') || nilai.Contains('\r'))
            return "\"" + nilai.Replace("\"", "\"\"") + "\"";

        return nilai;
    }
}