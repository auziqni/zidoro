# zidoro

Aplikasi Pomodoro fleksibel untuk Windows 11 yang berjalan di background dan mencatat sesi fokus.

> **Status:** Planning. Spesifikasi MVP 01 sudah disusun, fondasi project WPF mulai dikerjakan.

## Latar belakang

Waktu mudah hilang tanpa disadari: kadang tidak produktif, kadang terlalu fokus hingga lupa bergerak. zidoro memberi penanda waktu tanpa memaksa berhenti saat sedang fokus.

## Fitur yang direncanakan (MVP 01)

- Durasi fokus, break, dan jendela pembatalan dapat diatur dalam detik melalui konfigurasi.
- Hyper focus untuk melanjutkan sesi melewati target fokus yang dikonfigurasi.
- Status sesi otomatis: `not finish`, `selesai`, atau `hyper selesai`.
- Project yang mengikuti sesi sebelumnya dan daftar task per sesi.
- Ikon tray, hotkey `Ctrl+Alt+P`, dan notifikasi.
- Penyimpanan sesi ke PostgreSQL lokal.
- Log aktivitas dengan rotasi file.

## Teknologi

- C# (.NET 10) dan WPF
- PostgreSQL lokal
- Serilog
- VS Code

## Kebutuhan

- Windows 11
- .NET 10 SDK
- Windows App SDK Runtime 2.7.2
- PostgreSQL yang sudah terpasang dan berjalan

## Dokumentasi

| File                                               | Isi                                 |
| -------------------------------------------------- | ----------------------------------- |
| [`project.md`](project.md)                         | Arah, keputusan, dan riwayat proyek |
| [`mvp01.md`](mvp01.md)                             | Spesifikasi rinci MVP 01            |
| [`mvp01-step.md`](mvp01-step.md)                   | Urutan pengerjaan MVP 01            |
| [`PROJECT_MD_STANDARD.md`](PROJECT_MD_STANDARD.md) | Standar penulisan dokumen           |

## Rencana berikutnya

- **MVP 02:** halaman History, kirim data ke server, pengelolaan project, dan dashboard.
- **MVP 03:** integrasi MQTT dengan tombol dan lampu indikator ESP32.
