# zidoro

Aplikasi Pomodoro fleksibel untuk Windows 11 yang berjalan di background dan mencatat sesi fokus.

> **Status:** MVP 01 selesai. MVP 02 sedang dikembangkan.

## Latar belakang

Waktu mudah hilang tanpa disadari: kadang tidak produktif, kadang terlalu fokus hingga lupa bergerak. zidoro memberi penanda waktu tanpa memaksa berhenti saat sedang fokus.

## Fitur MVP 01

- Durasi fokus, break, dan jendela pembatalan dapat diatur dalam detik melalui konfigurasi.
- Hyper focus untuk melanjutkan sesi melewati target fokus yang dikonfigurasi.
- Status sesi otomatis: `not finish`, `selesai`, atau `hyper selesai`.
- Project yang mengikuti sesi sebelumnya dan daftar task per sesi.
- Ikon tray, hotkey `Ctrl+Alt+P`, dan notifikasi.
- Penyimpanan sesi ke PostgreSQL lokal.
- Log aktivitas dengan rotasi file.

## Fitur MVP 02

- Pengaturan durasi Pomodoro dan pengingat idle.
- Tema gelap untuk semua window.
- History untuk melihat, mengedit, dan menghapus sesi.
- Ringkasan harian durasi fokus dan project.
- Pengingat idle dengan tombol untuk memulai sesi.
- Shortcut internal `Alt+Q` untuk quit dari window utama atau menutup dialog Settings/History, `Alt+E` untuk Settings, dan `Alt+W` untuk buka/tutup History atau menutup Settings.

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

| File                                                            | Isi                                 |
| --------------------------------------------------------------- | ----------------------------------- |
| [`project.md`](project.md)                                      | Arah, keputusan, dan riwayat proyek |
| [`dproject/mvp01.md`](dproject/mvp01.md)                        | Spesifikasi rinci MVP 01            |
| [`dproject/mvp01-step.md`](dproject/mvp01-step.md)              | Urutan pengerjaan MVP 01            |
| [`dproject/mvp02.md`](dproject/mvp02.md)                        | Spesifikasi rinci MVP 02            |
| [`dproject/mvp02-step.md`](dproject/mvp02-step.md)              | Urutan pengerjaan MVP 02            |
| [`dproject/PROJECT_MD_STANDARD.md`](dproject/PROJECT_MD_STANDARD.md) | Standar penulisan dokumen       |

## Rencana berikutnya

- **MVP 02:** selesaikan verifikasi Settings, tema gelap, History, ringkasan harian, dan pengingat idle.
- Pengiriman data ke server, pengelolaan project, dan dashboard tetap di luar scope MVP 02.
- **MVP 03:** integrasi MQTT dengan tombol dan lampu indikator ESP32.
