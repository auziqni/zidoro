# zidoro MVP 02 Step

## phase 1: fondasi

- [x] S01 Perluas konfigurasi MVP02
  - fitur: settings
  - butuh: -
  - kerjakan: tambahkan field MVP02 yang belum ada, default config baru, konversi menit:detik ke detik, dan validasi sesuai `mvp02.md` bagian `settings`
  - selesai jika: nilai lama tidak berubah, field baru mendapat default, batas idle awal lima kali `focus`, dan nilai tidak valid ditolak
- [x] S02 Siapkan tema gelap bersama
  - fitur: dark mode
  - butuh: -
  - kerjakan: buat resource tema gelap bersama dan terapkan pada window utama serta status bar
  - selesai jika: window utama dan status bar memakai tema gelap dengan teks yang terbaca

## phase 2: pengaturan

- [x] S03 Buat halaman Settings
  - fitur: settings
  - butuh: S01, S02
  - kerjakan: sediakan pengaturan durasi Pomodoro dan pengingat idle sesuai `mvp02.md` bagian `settings`
  - selesai jika: perubahan tersimpan lokal, berlaku pada sesi berikutnya, dan tampilannya gelap

## phase 3: History

- [x] S04 Tampilkan daftar sesi
  - fitur: history
  - butuh: S02
  - kerjakan: baca sesi per tanggal dengan sesi terbaru di atas dan tampilkan seluruh field History
  - selesai jika: sesi tersimpan tampil dengan tema gelap tanpa mengubah baris database
- [x] S05 Edit project dan task
  - fitur: history
  - butuh: S04
  - kerjakan: izinkan edit project dan daftar task pada sesi yang dipilih, tanpa mengubah field lain, dan terapkan `tanpa project` untuk nilai kosong
  - selesai jika: edit memperbarui baris yang sama, bertahan setelah restart, dan tercatat di log
- [x] S06 Hapus sesi dengan konfirmasi
  - fitur: history
  - butuh: S04
  - kerjakan: minta konfirmasi sebelum menghapus sesi dari database
  - selesai jika: batal mempertahankan sesi, konfirmasi menghapusnya, dan penghapusan tercatat di log

## phase 4: ringkasan

- [x] S07 Tampilkan ringkasan harian
  - fitur: ringkasan harian
  - butuh: S05, S06
  - kerjakan: hitung durasi fokus, jumlah sesi, dan durasi per project sesuai `mvp02.md` bagian `ringkasan harian`
  - selesai jika: ringkasan memakai tanggal mulai, mencakup `not finish`, dan diperbarui setelah simpan, edit, atau hapus

## phase 5: pengingat idle

- [x] S08 Hitung waktu pengingat idle
  - fitur: pengingat idle
  - butuh: S01, S03
  - kerjakan: hitung batas idle saat state `IDLE`, jeda saat window Zidoro aktif, dan reset sesuai aturan `mvp02.md`
  - selesai jika: default batas lima kali `focus`, nilai kustom, lock, sleep, unlock, dan wake mengikuti aturan
- [x] S09 Tampilkan toast pengingat idle
  - fitur: pengingat idle
  - butuh: S08
  - kerjakan: tampilkan toast **Start**, dukung pengulangan, dan catat kemunculan serta pemakaian tombol
  - selesai jika: **Start** memulai sesi, toast mengikuti toggle Settings, dan pengulangan memakai interval yang ditentukan

## phase 6: shortcut internal

- [x] S10 Tambahkan shortcut internal
  - fitur: shortcut internal
  - butuh: S03, S04
  - kerjakan: dukung `Alt+Q`, `Alt+E`, dan `Alt+W` sesuai window aktif dan `mvp02.md` bagian `shortcut internal`
  - selesai jika: quit dari window utama meminta konfirmasi, `Alt+Q` menutup dialog aktif, dan `Alt+W` membuka History dari window utama atau Settings

## phase 7: verifikasi

- [x] S11 Uji penerimaan MVP02
  - fitur: fondasi
  - butuh: S07, S09, S10
  - kerjakan: jalankan semua checklist acceptance di `mvp02.md` pada Settings, tema, History, ringkasan, pengingat idle, dan shortcut internal
  - selesai jika: semua kriteria MVP02 lolos tanpa mengubah skema tabel `sessions`
