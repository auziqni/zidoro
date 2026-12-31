# zidoro MVP 01 Step

## phase 1: fondasi

- [x] S01 Siapkan project WPF
  - fitur: fondasi
  - butuh: -
  - kerjakan: siapkan project WPF .NET 10 yang sudah ada untuk pengembangan di VS Code
  - selesai jika: project berhasil di-build dan window kosong terbuka
- [x] S02 Pasang Serilog
  - fitur: log aktivitas
  - butuh: S01
  - kerjakan: atur file sink, rotasi, dan level sesuai `mvp01.md` bagian `logging`
  - selesai jika: file log berisi catatan app dibuka dan ditutup
- [x] S03 Batasi satu instance
  - fitur: tray dan hotkey
  - butuh: S02
  - kerjakan: tolak instance kedua saat app sudah berjalan
  - selesai jika: membuka app dua kali hanya menghasilkan satu proses

## phase 2: logika sesi

- [x] S04 Buat timer dan state dasar
  - fitur: timer sesi
  - butuh: S03
  - kerjakan: buat state `IDLE`, `FOCUS`, `BREAK` dan tombol uji berdurasi singkat sementara
  - selesai jika: tombol uji menjalankan alur `IDLE`, `FOCUS`, `BREAK`, lalu kembali ke `IDLE`
- [x] S05 Tambahkan batal dan akhiri
  - fitur: timer sesi
  - butuh: S04
  - kerjakan: terapkan **Batal**, **Akhiri Sekarang**, dan **End Now** sesuai fitur timer sesi
  - selesai jika: test menit ke-4 dan ke-10 lolos
- [x] S06 Tambahkan hyper focus
  - fitur: hyper focus
  - butuh: S05
  - kerjakan: terapkan `HYPER`, **More Time**, dan **Ambil Break**
  - selesai jika: test durasi fitur hyper focus lolos
- [x] S07 Tentukan status sesi
  - fitur: status sesi
  - butuh: S06
  - kerjakan: hitung status, durasi, waktu mulai, dan waktu selesai
  - selesai jika: test semua baris tabel status lolos

## phase 3: antarmuka

- [x] S08 Buat window utama
  - fitur: tray dan hotkey
  - butuh: S07
  - kerjakan: tampilkan timer dan tombol sesuai tabel `states`
  - selesai jika: satu sesi penuh bisa dijalankan dari window
- [x] S09 Tambahkan ikon tray dan hotkey
  - fitur: tray dan hotkey
  - butuh: S08
  - kerjakan: buat ikon berwarna, tutup ke tray, dan `Ctrl+Alt+P`
  - selesai jika: timer tetap akurat saat window ditutup
- [x] S10 Tambahkan input project
  - fitur: input project
  - butuh: S09
  - kerjakan: buat input project, simpan project terakhir secara lokal, terapkan `tanpa project`
  - selesai jika: project tetap terisi setelah app dibuka ulang
- [x] S11 Tambahkan daftar task
  - fitur: daftar task
  - butuh: S10
  - kerjakan: buat input task, kotak daftar, **Enter**, dan tombol **x**
  - selesai jika: semua kriteria fitur daftar task lolos

## phase 4: penyimpanan

- [x] S12 Hubungkan PostgreSQL
  - fitur: penyimpanan database
  - butuh: S11
  - kerjakan: baca file konfigurasi, buka koneksi, buat tabel sesuai bagian `data`
  - selesai jika: tabel terbuat dan password tidak muncul di log
- [x] S13 Simpan sesi
  - fitur: penyimpanan database
  - butuh: S12
  - kerjakan: simpan satu baris saat durasi fokus melebihi `pomodoro.cancelTime`; tangani kegagalan tanpa menghentikan timer
  - selesai jika: kriteria fitur penyimpanan database lolos
- [x] S14 Tampilkan daftar project lama
  - fitur: input project
  - butuh: S13
  - kerjakan: ambil nama project dari database sebagai pilihan
  - selesai jika: project dari sesi sebelumnya bisa dipilih

## phase 5: notifikasi dan sistem

- [x] S15 Buat notifikasi dasar
  - fitur: notifikasi
  - butuh: S14
  - kerjakan: tampilkan banner dan suara pada waktu di fitur notifikasi
  - selesai jika: banner muncul tanpa me-minimize window
- [x] S16 Tambahkan aksi banner
  - fitur: notifikasi
  - butuh: S15
  - kerjakan: hubungkan **End Now**, **More Time**, dan klik banner
  - selesai jika: aksi banner sama dengan tombol window
- [x] S17 Buat notifikasi kontras
  - fitur: notifikasi
  - butuh: S16
  - kerjakan: terapkan notif hyper mulai kelipatan ke-3 durasi `pomodoro.focus`
  - selesai jika: notifikasi tetap muncul di setiap kelipatan durasi focus dan notif hyper dipakai mulai kelipatan ke-3
- [x] S18 Tangani event sistem
  - fitur: penanganan sistem
  - butuh: S17
  - kerjakan: tangani lock/unlock, sleep/wake, quit, dan shutdown; akhiri sesi sesuai state dan catat event PC pada level `DEBUG`
  - selesai jika: kriteria fitur penanganan sistem lolos

## phase 6: verifikasi

- [x] S19 Lengkapi catatan log
  - fitur: log aktivitas
  - butuh: S18
  - kerjakan: periksa semua kejadian di bagian `logging` sudah tercatat
  - selesai jika: kriteria fitur log aktivitas lolos
- [x] S20 Uji penerimaan
  - fitur: fondasi
  - butuh: S19
  - kerjakan: jalankan semua checklist `acceptance` dengan durasi asli
  - selesai jika: semua kriteria di `mvp01.md` lolos
