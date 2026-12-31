# zidoro MVP 02

## overview

MVP 02 membuat zidoro bisa diatur, lebih nyaman dilihat, dan menampilkan data sesi. Arah dan keputusan ada di `project.md`.

Fitur: settings, dark mode, history, ringkasan harian, pengingat idle, shortcut internal.

## states

State, tombol, dan warna ikon tray tidak berubah dari `mvp01.md`.

| State   | Pengingat idle | Settings, History, ringkasan |
| ------- | -------------- | ---------------------------- |
| `IDLE`  | Aktif jika diaktifkan di Settings | Bisa dibuka |
| `FOCUS` | Nonaktif       | Bisa dibuka                  |
| `BREAK` | Nonaktif       | Bisa dibuka                  |
| `HYPER` | Nonaktif       | Bisa dibuka                  |

## flow

1. App dibuka dengan tema gelap dan menampilkan ringkasan hari ini.
2. Dari window utama, pengguna membuka **Settings** atau **History**.
3. Jika app terlalu lama `IDLE`, pengingat idle muncul.
4. Pengguna memulai sesi dari window atau dari pengingat.
5. Setelah sesi tersimpan, ringkasan dan History diperbarui.
6. Pengguna dapat menjalankan perintah umum melalui shortcut internal saat window Zidoro aktif.

## features

### shortcut internal

#### rules

- Shortcut internal berlaku saat salah satu window Zidoro aktif dan bukan hotkey global.
- `Alt+Q` menutup aplikasi melalui alur quit hanya dari window utama tanpa window dialog terbuka.
- `Alt+Q` menutup Settings atau History yang sedang aktif tanpa menutup aplikasi.
- `Alt+E` membuka Settings kecuali Settings sudah aktif.
- `Alt+W` membuka History dari window utama untuk mengedit sesi.
- `Alt+W` menutup Settings atau History yang sedang aktif.

#### acceptance

- [ ] `Alt+Q` dari window utama mengakhiri sesi aktif, menunggu penyimpanan, lalu menutup aplikasi.
- [ ] `Alt+Q` dari Settings atau History hanya menutup window aktif dan membiarkan aplikasi berjalan.
- [ ] `Alt+E` membuka Settings dari window utama atau History.
- [ ] `Alt+W` dari window utama membuka History.
- [ ] `Alt+W` dari Settings atau History hanya menutup window aktif.
- [ ] Shortcut tidak berjalan saat aplikasi lain yang aktif.

### settings

#### rules

- Halaman Settings mengubah `focus`, `break`, dan `cancelTime` pada object `pomodoro`.
- Halaman Settings mengatur pengingat idle: aktif atau nonaktif, serta batas idle.
- Pengingat idle aktif secara bawaan dan dapat dimatikan di Settings.
- Batas idle awal adalah lima kali durasi `focus`; pengguna dapat mengubahnya.
- Durasi ditampilkan dalam format menit:detik dan disimpan dalam detik.
- Config baru memakai nilai bawaan `focus` 25 menit, `break` 5 menit, dan `cancelTime` 5 menit. Nilai pada config yang sudah ada tidak ditimpa.
- Config lama hanya mendapat field MVP02 yang belum tersedia; nilai yang sudah ada tetap dipertahankan.
- Perubahan disimpan lokal dan tetap berlaku setelah app dibuka ulang.
- Perubahan durasi berlaku mulai sesi berikutnya.
- Semua durasi harus lebih dari 0, `focus` harus lebih besar dari `break` dan `cancelTime`.
- Status sesi lama tidak dihitung ulang.

#### acceptance

- [ ] `focus`, `break`, dan `cancelTime` yang diubah dipakai pada sesi berikutnya.
- [ ] Mengubah `focus` saat sesi berjalan tidak mengubah sesi tersebut.
- [ ] Nilai tidak valid ditolak dengan pesan.
- [ ] Pengaturan tetap ada setelah app dibuka ulang.
- [ ] Nilai config yang sudah ada tidak berubah hanya karena app dibuka.
- [ ] Batas idle awal sama dengan lima kali `focus`, dan perubahan batas tetap tersimpan.

### dark mode

#### rules

- Area konten semua window dan halaman memakai tema gelap.
- Title bar native mengikuti pilihan tema aplikasi Windows.
- Warna ikon tray tetap mengikuti state.

#### acceptance

- [ ] Konten window utama, Settings, History, dan status bar tampil gelap.
- [ ] Title bar mengikuti tema terang atau gelap Windows.
- [ ] Teks, input, dan tombol terbaca jelas.

### history

#### rules

- History menampilkan sesi per tanggal, terbaru di atas.
- Setiap baris berisi waktu mulai, waktu selesai, durasi, status, project, dan task.
- Pengguna dapat mengedit project dan daftar task.
- Pengguna dapat menghapus sesi setelah mengonfirmasi tindakan.
- Waktu, durasi, dan status tidak dapat diedit.
- Project kosong disimpan sebagai `tanpa project`.
- Jika database tidak tersambung, History menampilkan pesan dan timer tetap berjalan.

#### acceptance

- [ ] Sesi baru muncul di History setelah tersimpan.
- [ ] Perubahan project dan task tetap ada setelah app dibuka ulang.
- [ ] Edit tidak menambah baris baru di database.
- [ ] Sesi hanya dihapus setelah pengguna mengonfirmasi.
- [ ] Database mati tidak membuat app tertutup.

### ringkasan harian

#### rules

- Ringkasan tampil di window utama untuk tanggal hari ini.
- Isi ringkasan: total durasi fokus, jumlah sesi, dan durasi per project.
- Sesi dihitung pada tanggal sesi dimulai.
- Semua sesi tersimpan ikut dihitung, termasuk `not finish`.
- Jika database tidak tersedia, ringkasan menampilkan status tidak tersedia atau pesan error, bukan nilai nol.

#### acceptance

- [ ] Total durasi sama dengan jumlah durasi sesi hari ini.
- [ ] Ringkasan diperbarui setelah sesi tersimpan atau project diedit.
- [ ] Ringkasan diperbarui setelah sesi dihapus.
- [ ] Hari tanpa sesi menampilkan nol.
- [ ] Database tidak tersedia ditampilkan sebagai tidak tersedia/error; timer tetap berjalan.

### pengingat idle

#### rules

- Toast muncul jika app `IDLE` melewati batas idle.
- Hitungan dimulai ulang setelah sesi berakhir, unlock, atau wake.
- Hitungan dijeda saat window Zidoro aktif dan dilanjutkan saat tidak ada window Zidoro yang aktif.
- Pengingat tidak muncul saat perangkat terkunci atau tidur.
- Toast memuat tombol **Start**.
- Jika diabaikan, pengingat muncul lagi setelah satu batas idle.
- Pengingat dapat dimatikan di Settings.

#### acceptance

- [ ] Toast muncul setelah batas idle terlewati saat app `IDLE`.
- [ ] Toast tidak muncul saat sesi berjalan atau window Zidoro aktif.
- [ ] Toast tidak muncul saat perangkat terkunci atau tidur.
- [ ] Jika toast diabaikan, pengingat berikutnya muncul setelah satu batas idle.
- [ ] Tombol **Start** memulai sesi.
- [ ] Pengingat yang dimatikan tidak muncul.

## data

- Tabel `sessions` dari MVP 01 dipakai tanpa kolom baru.
- History mengubah hanya kolom `project` dan `tasks` saat mengedit sesi.
- History menghapus baris sesi setelah pengguna mengonfirmasi penghapusan.
- Ringkasan dihitung dari kolom `tanggal`, `durasi_fokus_detik`, dan `project`.
- Pengaturan disimpan di `%LOCALAPPDATA%\zidoro\config.json`, bukan di database.
- Batas idle dan status pengingat disimpan pada `idleReminder.limitSeconds` dan `idleReminder.enabled`.

## logging

Lokasi, rotasi, dan level tidak berubah dari `mvp01.md`. Kejadian tambahan:

- `INFO`: pengaturan diubah, beserta nilai lama dan baru.
- `INFO`: sesi diedit, beserta `id`, project, dan task.
- `INFO`: sesi dihapus, beserta `id`.
- `INFO`: pengingat idle muncul atau dipakai untuk **Start**.
- `ERROR`: gagal membaca, mengubah, atau menyimpan data dan pengaturan.

## open questions

- belum ada
