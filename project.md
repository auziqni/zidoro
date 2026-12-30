# zidoro

## overview

| Field           | Detail                                                                                                          |
| --------------- | --------------------------------------------------------------------------------------------------------------- |
| Problem         | Pemilik proyek sering kehilangan jejak waktu: kadang tidak produktif, kadang terlalu fokus hingga lupa bergerak |
| Target User     | Developer pengguna Windows 11                                                                                   |
| Solution        | Aplikasi Pomodoro fleksibel yang berjalan di background dan mencatat sesi fokus                                 |
| Tech Stack      | C# (.NET 10), WPF, PostgreSQL lokal, Serilog, VS Code                                                           |
| Status          | Planning                                                                                                        |
| Active Revision | rev-01 (2026-12-31)                                                                                            |

## files

- `project.md`: arah, kondisi berlaku, keputusan, dan riwayat proyek
- `mvp01.md`: spesifikasi rinci MVP 01
- `mvp01-step.md`: tahap pengerjaan MVP 01

## glossary

- sesi: satu waktu fokus yang tidak terputus break dan dicatat sebagai satu baris data.
- break: jeda yang durasinya diatur oleh `pomodoro.break` dan tidak dihitung dalam sesi.
- hyper focus: kelanjutan sesi fokus melewati `pomodoro.focus` melalui tombol More Time.
- project: nama kelompok pekerjaan yang menaungi banyak sesi.
- task: satu hal yang dikerjakan dan dicatat dalam daftar milik sesi.
- log: catatan aktivitas aplikasi dalam file yang berganti secara berkala.

## current

### features

- [planned] (mvp01) timer sesi: menghitung fokus dan break sesuai object `pomodoro`.
- [planned] (mvp01) hyper focus: melanjutkan sesi fokus melewati target `pomodoro.focus`.
- [planned] (mvp01) status sesi: menentukan status sesi dari durasi fokus.
- [doing] (mvp01) input project: mengisi project dan memilih project lama.
- [doing] (mvp01) daftar task: menambah task dengan Enter dan menghapus dengan tombol x.
- [doing] (mvp01) status bar: menampilkan status database dan pesan log terbaru.
- [planned] (mvp01) tray dan hotkey: menjalankan aplikasi di background dengan akses cepat.
- [planned] (mvp01) notifikasi: menampilkan banner dan suara pada waktu penting.
- [planned] (mvp01) penanganan sistem: menutup sesi saat lock, sleep, quit, atau shutdown.
- [doing] (mvp01) penyimpanan database: menyimpan setiap sesi ke PostgreSQL lokal.
- [planned] (mvp01) log aktivitas: mencatat aktivitas aplikasi ke file rolling.

### decisions

- durasi Pomodoro: `focus`, `break`, dan `cancelTime` diatur dalam detik pada object `pomodoro`.
  - alasan: durasi dapat diubah untuk pengujian dan pemakaian normal tanpa mengubah kode.
- penyimpanan sesi: sesi dicatat jika durasi fokus lebih besar dari `cancelTime`.
  - alasan: sesi uji yang melewati jendela pembatalan dapat diverifikasi di database.
- status sesi: durasi dibandingkan dengan `cancelTime` dan `focus` untuk menentukan `not finish`, `selesai`, atau `hyper selesai`.
  - alasan: status mengikuti target Pomodoro yang sedang dikonfigurasi.
- durasi tersimpan: PostgreSQL menyimpan durasi fokus aktual dalam detik dan log menampilkan menit:detik.
  - alasan: pencatatan sampai detik mempertahankan durasi aktual tanpa pembulatan menit.
- waktu selesai: waktu selesai sesi adalah waktu fokus berakhir.
  - alasan: break hanya jeda kosong.
- More Time: waktu break yang sudah berjalan dihitung sebagai fokus.
  - alasan: pengguna yang menekan More Time dianggap tetap bekerja.
- project: sesi baru memakai project dari sesi sebelumnya.
  - alasan: pengguna tidak perlu mengetik ulang project yang sama.
- project kosong: aplikasi menyimpan project kosong sebagai `tanpa project`.
  - alasan: setiap sesi tersimpan tanpa menahan pengguna.
- task: task bersifat opsional dan daftar task kosong pada sesi baru.
  - alasan: daftar task hanya milik satu sesi.
- teks belum di-Enter: aplikasi membuang teks task yang belum di-Enter.
  - alasan: hanya Enter yang menandai task sebagai catatan.
- database: aplikasi memakai satu tabel PostgreSQL dan membuat tabel secara otomatis.
  - alasan: data sesi perlu bisa dilihat dan diedit pada MVP lanjutan.
- waktu simpan: aplikasi menyimpan sesi secara otomatis saat sesi berakhir.
  - alasan: satu kali penyimpanan membuat alur data sederhana.
- kehilangan data: data sesi yang gagal tersimpan dibiarkan hilang.
  - alasan: log aktivitas menggantikan penyimpanan cadangan.
- log: Serilog menulis ke `%LOCALAPPDATA%\zidoro\logs\`.
  - alasan: pemilik proyek ingin semua aktivitas aplikasi bisa ditelusuri.
- rotasi log: log berganti harian, maksimal 10 MB per file, dan menyimpan 14 file.
  - alasan: ukuran log perlu tetap terbatas.
- level log: log memakai `INFO`, `WARNING`, dan `ERROR` beserta stack trace.
  - alasan: level log memisahkan aktivitas biasa dari masalah.
- isi log: log mencatat nama project dan teks task.
  - alasan: sesi yang gagal tersimpan bisa disalin manual dari log.

### constraints

- platform: aplikasi berjalan di Windows 11.
  - alasan: Windows 11 adalah target pemilik proyek.
- instance: hanya satu instance aplikasi yang boleh berjalan.
  - alasan: satu timer mencegah catatan sesi ganda.
- PostgreSQL: pemilik proyek memasang PostgreSQL secara manual, aplikasi hanya terhubung.
  - alasan: PostgreSQL sudah terpasang di PC.
- keamanan: log tidak pernah mencatat password database.
  - alasan: file log bisa dibaca sebagai teks biasa.
- Focus Windows: pengguna mengatur Do Not Disturb secara manual.
  - alasan: Microsoft membatasi kontrol sesi Focus lewat API.

### rejected

- input teks: input judul dan note.
  - alasan: input project dan daftar task sudah cukup.
- penyimpanan: file CSV sebagai tempat data sesi.
  - alasan: PostgreSQL menggantikan CSV.
- tombol data: tombol Buka File Data.
  - alasan: aplikasi tidak lagi memakai file data.
- draf lokal: penyimpanan cadangan sesi sebelum masuk database.
  - alasan: pemilik proyek menerima risiko kehilangan data.
- jeda: fitur pause pada timer.
  - alasan: sesi adalah waktu fokus yang tidak terputus.

### out-of-scope

- (mvp02) halaman History untuk melihat dan mengedit data sesi.
- (mvp02) pengiriman data sesi ke server.
- (mvp02) pengelolaan project dengan konsep seperti Git.
- (mvp02) dashboard bergaya GitKraken atau Tower.
- (mvp03) pengiriman pesan MQTT.
- (mvp03) tombol start dan stop pada ESP32.
- (mvp03) lampu indikator merah fokus, biru break, dan hijau free.

## project

### initial (2026-12-30)

#### feature

- (mvp01) timer sesi
- (mvp01) hyper focus
- (mvp01) status sesi
- (mvp01) input project
- (mvp01) daftar task
- (mvp01) tray dan hotkey
- (mvp01) notifikasi
- (mvp01) penanganan sistem
- (mvp01) penyimpanan database
- (mvp01) log aktivitas

#### feature explanation

- **alur sesi**
  - Banner menit ke-25 menyediakan tombol End Now dan More Time.
  - Mode hyper focus menyediakan tombol End Now dan Ambil Break.
  - Detail state dan alur sesi berada di `mvp01.md`.
  - alasan: pengguna bisa memilih berhenti atau melanjutkan fokus.
- **akses aplikasi**
  - Ikon tray berubah warna mengikuti state aplikasi.
  - Hotkey `Ctrl+Alt+P` membuka window aplikasi.
  - alasan: aplikasi berjalan di background dan harus cepat dibuka.
- **notifikasi**
  - Notifikasi muncul setiap 25 menit fokus dan saat break habis.
  - Notifikasi menjadi lebih kontras mulai menit ke-75.
  - alasan: fokus panjang membutuhkan peringatan yang lebih jelas.
- **penyimpanan data**
  - Aplikasi menyimpan satu baris per sesi ke PostgreSQL lokal.
  - Format tabel dirinci di `mvp01.md`.
  - alasan: database menyiapkan halaman History pada MVP 02.
- **log aktivitas**
  - Serilog mencatat aktivitas, peringatan, dan error aplikasi.
  - alasan: log membantu menelusuri masalah dan data yang gagal tersimpan.

### rev-01 (2026-12-31)

#### feature explanation

- **presisi durasi**
  - alasan: pemilik proyek meminta durasi sesi disimpan sampai detik dan ditampilkan dalam format menit:detik.
  - durasi database berubah dari `durasi_fokus_menit` menjadi `durasi_fokus_detik`.
  - log menampilkan durasi dengan format `menit:detik`.

## chronicle

- belum ada MVP yang selesai
