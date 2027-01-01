# zidoro

## overview

| Field           | Detail                                                                                                          |
| --------------- | --------------------------------------------------------------------------------------------------------------- |
| Problem         | Pemilik proyek sering kehilangan jejak waktu: kadang tidak produktif, kadang terlalu fokus hingga lupa bergerak |
| Target User     | Developer pengguna Windows 11                                                                                   |
| Solution        | Aplikasi Pomodoro fleksibel yang berjalan di background dan mencatat sesi fokus                                 |
| Tech Stack      | C# (.NET 10), WPF, PostgreSQL lokal, Serilog, VS Code                                                           |
| Status          | In Progress                                                                                                     |
| Active Revision | rev-10 (2027-01-01)                                                                                            |

## files

- `project.md`: arah, kondisi berlaku, keputusan, dan riwayat proyek
- `dproject/mvp01.md`: spesifikasi rinci MVP 01
- `dproject/mvp01-step.md`: tahap pengerjaan MVP 01
- `dproject/mvp02.md`: spesifikasi rinci MVP 02
- `dproject/mvp02-step.md`: tahap pengerjaan MVP 02
- `dproject/PROJECT_MD_STANDARD.md`: standar dokumentasi proyek

## glossary

- sesi: rangkaian fokus yang dicatat sebagai satu baris dan dapat berlanjut setelah break melalui More Time.
- break: jeda berdurasi `pomodoro.break`; waktunya dihitung sebagai fokus hanya jika More Time dipilih.
- hyper focus: kelanjutan sesi fokus melewati `pomodoro.focus` melalui tombol More Time.
- project: nama kelompok pekerjaan yang menaungi banyak sesi.
- task: satu hal yang dikerjakan dan dicatat dalam daftar milik sesi.
- log: catatan aktivitas aplikasi dalam file yang berganti secara berkala.
- Settings: halaman untuk mengatur durasi Pomodoro dan pengingat idle.
- dark mode: konten semua window bertema gelap dan title bar mengikuti tema Windows.
- History: halaman untuk melihat, mengedit, dan menghapus sesi tersimpan.
- ringkasan harian: total durasi fokus dan jumlah sesi yang dikelompokkan per project.
- pengingat idle: toast saat aplikasi berada di `IDLE` melewati batas waktu yang diatur.
- shortcut internal: kombinasi tombol untuk menjalankan perintah saat window Zidoro aktif.

## current

### features

- [done] (mvp01) timer sesi: menghitung fokus dan break sesuai object `pomodoro`.
- [done] (mvp01) hyper focus: melanjutkan sesi fokus melewati target `pomodoro.focus`.
- [done] (mvp01) status sesi: menentukan status sesi dari durasi fokus.
- [done] (mvp01) input project: mengisi project dan memilih project lama.
- [done] (mvp01) daftar task: menambah task dengan Enter dan menghapus dengan tombol x.
- [done] (mvp01) status bar: menampilkan status database dan pesan log terbaru.
- [done] (mvp01) tray dan hotkey: menjalankan aplikasi di background dengan akses cepat.
- [done] (mvp01) notifikasi: mengirim toast pada milestone fokus dan saat break habis.
- [done] (mvp01) penanganan sistem: mengakhiri sesi saat lock, sleep, quit, atau shutdown.
- [done] (mvp01) penyimpanan database: menyimpan sesi ke PostgreSQL lokal.
- [done] (mvp01) log aktivitas: mencatat aktivitas aplikasi ke file rolling.
- [done] (mvp02) settings: mengatur durasi Pomodoro dan pengingat idle.
- [done] (mvp02) dark mode: menerapkan tema gelap pada konten window dan mengikuti tema Windows pada title bar.
- [done] (mvp02) history: melihat, mengedit, dan menghapus sesi tersimpan.
- [done] (mvp02) ringkasan harian: menampilkan durasi fokus dan sesi per project.
- [done] (mvp02) pengingat idle: mengingatkan pengguna saat aplikasi berada di `IDLE`.
- [done] (mvp02) shortcut internal: membuka window, menutup dialog aktif, atau quit sesuai shortcut dan window aktif.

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
- level log: log memakai `DEBUG`, `INFO`, `WARNING`, `ERROR`, dan metadata `SUCCESS`.
  - alasan: level log memisahkan diagnostik, aktivitas, masalah, dan hasil penyimpanan.
- isi log: log mencatat nama project dan teks task.
  - alasan: sesi yang gagal tersimpan bisa disalin manual dari log.
- notifikasi fokus: notifikasi muncul di setiap kelipatan `pomodoro.focus`; notif hyper mulai kelipatan ketiga.
  - alasan: milestone notifikasi mengikuti durasi fokus konfigurasi.
- event sistem: lock, sleep, quit, dan shutdown mengakhiri sesi; unlock dan wake tidak memulai sesi baru.
  - alasan: sesi tidak boleh berjalan tanpa pengawasan saat perangkat terkunci atau tidur.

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
  - Detail state dan alur sesi berada di `dproject/mvp01.md`.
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
  - Format tabel dirinci di `dproject/mvp01.md`.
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

### rev-02 (2026-12-31)

#### feature

- [MOD] (mvp01) timer sesi: dari planned menjadi done.
- [MOD] (mvp01) hyper focus: dari planned menjadi done.
- [MOD] (mvp01) status sesi: dari planned menjadi done.
- [MOD] (mvp01) input project: dari doing menjadi done.
- [MOD] (mvp01) daftar task: dari doing menjadi done.
- [MOD] (mvp01) status bar: dari doing menjadi done.
- [MOD] (mvp01) tray dan hotkey: dari planned menjadi done.
- [MOD] (mvp01) notifikasi: dari planned menjadi done.
- [MOD] (mvp01) penanganan sistem: dari planned menjadi done.
- [MOD] (mvp01) penyimpanan database: dari doing menjadi done.
- [MOD] (mvp01) log aktivitas: dari planned menjadi done.

#### feature explanation

- **penutupan MVP 01**
  - alasan: pemilik proyek mengonfirmasi S19 dan S20 setelah pengujian manual.
  - seluruh fitur MVP 01 memenuhi kriteria penerimaan.
- **definisi sesi dan break**
  - alasan: glosarium harus mencerminkan alur More Time yang berlaku.
  - [MOD] sesi: dari fokus tanpa break menjadi rangkaian fokus yang dapat berlanjut setelah break melalui More Time.
  - [MOD] break: dari jeda yang tidak dihitung dalam sesi menjadi jeda yang waktunya dihitung sebagai fokus hanya jika More Time dipilih.
- **notifikasi fokus**
  - alasan: milestone notifikasi perlu mengikuti konfigurasi Pomodoro.
  - notif hyper mulai pada kelipatan ketiga durasi `pomodoro.focus`.
- **event siklus hidup PC**
  - alasan: sesi fokus harus berakhir saat lock, sleep, quit, atau shutdown.
  - event PC dicatat pada level `DEBUG`; unlock dan wake tidak memulai sesi otomatis.

### rev-03 (2026-12-31)

#### feature

- [ADD] (mvp02) settings.
- [ADD] (mvp02) dark mode.
- [MOD] (mvp02) history: dari out-of-scope menjadi planned.
- [ADD] (mvp02) ringkasan harian.
- [ADD] (mvp02) pengingat idle.

#### feature explanation

- **scope MVP02**
  - alasan: pemilik proyek menyetujui scope MVP02 untuk disusun menjadi tahap pengerjaan.
  - MVP02 mencakup Settings, dark mode, History, ringkasan harian, dan pengingat idle.
  - History dapat menghapus sesi setelah pengguna mengonfirmasi.
  - Pengingat idle tidak memakai pengaturan jam kerja.
  - Batas idle awal adalah lima kali durasi `focus` dan dapat diubah pengguna.

### rev-04 (2027-01-01)

#### feature

- [MOD] (mvp02) dark mode: dari tema gelap pada semua window menjadi konten gelap dengan title bar mengikuti tema Windows.

#### feature explanation

- **tema window**
  - alasan: pemilik proyek meminta latar lebih gelap dan title bar mengikuti tema Windows.
  - Konten aplikasi memakai palet gelap.
  - Title bar native mengikuti preferensi tema aplikasi Windows.

### rev-05 (2027-01-01)

#### feature

- [ADD] (mvp02) shortcut internal.

#### feature explanation

- **shortcut internal**
  - alasan: pemilik proyek meminta akses cepat ke quit, Settings, dan History melalui shortcut.
  - Shortcut `Alt+Q`, `Alt+E`, dan `Alt+W` aktif saat window Zidoro fokus.
  - `Alt+Q` memakai alur quit yang mengakhiri sesi aktif dan menunggu penyimpanan.

### rev-06 (2027-01-01)

#### feature

- [MOD] (mvp02) shortcut internal: dari `Alt+W` membuka History dan `Alt+Q` quit dari window mana pun menjadi `Alt+W` membuka History dari window utama atau menutup dialog, dan `Alt+Q` quit dari window utama tanpa dialog.

#### feature explanation

- **shortcut internal**
  - alasan: pemilik proyek menetapkan perilaku berbeda saat Settings atau History aktif.
  - `Alt+W` menutup Settings atau History yang aktif dan membuka History dari window utama.
  - `Alt+Q` hanya menjalankan quit dari window utama tanpa dialog terbuka.

### rev-07 (2027-01-01)

#### feature

- [MOD] (mvp02) shortcut internal: dari `Alt+Q` tidak beraksi pada dialog menjadi menutup Settings atau History aktif tanpa menutup aplikasi.

#### feature explanation

- **shortcut internal**
  - alasan: pemilik proyek melaporkan `Alt+Q` tidak menutup popup Settings dan History.
  - `Alt+Q` menutup dialog aktif; dari window utama tanpa dialog, `Alt+Q` tetap menjalankan quit.

### rev-08 (2027-01-01)

#### feature

- [MOD] (mvp02) shortcut internal: dari quit langsung menjadi quit dengan konfirmasi dari window utama.

#### feature explanation

- **konfirmasi quit**
  - alasan: pemilik proyek meminta konfirmasi sebelum aplikasi ditutup.
  - Pilihan **No** membatalkan quit tanpa mengakhiri sesi aktif.
  - Pilihan **Yes** mengakhiri sesi aktif, menunggu penyimpanan, lalu menutup aplikasi.
  - Perintah **Exit** tray memakai konfirmasi; shutdown sistem tetap tanpa dialog.

### rev-09 (2027-01-01)

#### feature

- [MOD] (mvp02) shortcut internal: dari `Alt+W` menutup dialog aktif menjadi hanya membuka History.

#### feature explanation

- **shortcut internal**
  - alasan: pemilik proyek menetapkan `Alt+W` hanya untuk membuka History.
  - `Alt+W` membuka History dari window utama atau Settings.
  - `Alt+Q` menutup Settings atau History yang aktif.

### rev-10 (2027-01-01)

#### feature

- [MOD] (mvp02) settings: dari planned menjadi done.
- [MOD] (mvp02) dark mode: dari planned menjadi done.
- [MOD] (mvp02) history: dari planned menjadi done.
- [MOD] (mvp02) ringkasan harian: dari planned menjadi done.
- [MOD] (mvp02) pengingat idle: dari planned menjadi done.
- [MOD] (mvp02) shortcut internal: dari doing menjadi done.

#### feature explanation

- **penutupan MVP02**
  - alasan: pemilik proyek mengonfirmasi MVP02 selesai.
  - Semua fitur MVP02 memenuhi kriteria penerimaan.

## chronicle

### mvp01 (selesai: 2026-12-31)

- referensi: `dproject/mvp01.md`
- timer sesi
- hyper focus
- status sesi
- input project
- daftar task
- status bar
- tray dan hotkey
- notifikasi
- penanganan sistem
- penyimpanan database
- log aktivitas

### mvp02 (selesai: 2027-01-01)

- referensi: `dproject/mvp02.md`
- Settings
- dark mode
- History
- ringkasan harian
- pengingat idle
- shortcut internal
