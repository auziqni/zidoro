# zidoro MVP 01

## overview

MVP 01 menghasilkan timer Pomodoro fleksibel untuk Windows 11 yang mencatat sesi ke PostgreSQL lokal. Arah, keputusan, dan alasan ada di `project.md`.

Fitur: timer sesi, hyper focus, status sesi, input project, daftar task, tray dan hotkey, status bar, notifikasi, penanganan sistem, penyimpanan database, log aktivitas.

## states

| State   | Arti                    | Ikon tray | Tombol                                                 |
| ------- | ----------------------- | --------- | ------------------------------------------------------ |
| `IDLE`  | Tidak ada sesi          | Hijau     | **Start**                                              |
| `FOCUS` | Fokus sebelum 25 menit  | Merah     | **Batal** (menit 0 sampai 5), lalu **Akhiri Sekarang** |
| `BREAK` | Break 5 menit           | Biru      | **End Now**, **More Time**                             |
| `HYPER` | Fokus melewati 25 menit | Ungu      | **End Now**, **Ambil Break**                           |

Pengecualian warna ikon diatur di fitur notifikasi.

## flow

1. **Start** memulai sesi (`FOCUS`).
2. Pada menit ke-25, app masuk `BREAK`.
3. Saat `BREAK`:
   - **End Now** atau break habis: sesi ditutup, app kembali ke `IDLE`.
   - **More Time:** sesi yang sama berlanjut di `HYPER`.
4. Saat `HYPER`:
   - **End Now:** sesi ditutup, app kembali ke `IDLE`.
   - **Ambil Break:** app masuk `BREAK` seperti langkah 3.
5. Sesi yang ditutup disimpan ke database.

## features

### timer sesi

#### rules

- Fokus berdurasi 25 menit dan break berdurasi 5 menit.
- Tidak ada jeda (pause).
- **Batal** menghentikan hitungan, tidak menyimpan apa pun, dan mengembalikan app ke `IDLE`.
- **Akhiri Sekarang** menghentikan hitungan seketika dan menutup sesi.
- Break tidak disimpan dan tidak menentukan waktu selesai sesi.

#### acceptance

- [ ] Timer tetap akurat saat window ditutup ke tray.
- [ ] Fokus 4 menit lalu **Batal** tidak menambah baris di database.
- [ ] **Akhiri Sekarang** pada menit ke-10 menyimpan sesi berdurasi 10 menit.
- [ ] Break yang habis tanpa aksi mengembalikan app ke `IDLE`.

### hyper focus

#### rules

- **More Time** melanjutkan sesi yang sama.
- Waktu break yang sudah berjalan dihitung sebagai fokus saat **More Time** ditekan.
- **Ambil Break** dapat dipakai berulang dalam satu sesi.
- Jika sesi ditutup dari break, fokus berakhir saat break dimulai.

#### acceptance

- [ ] **More Time** pada menit ke-2 break membuat durasi fokus menjadi 27 menit.
- [ ] `HYPER` menampilkan **End Now** dan **Ambil Break**.
- [ ] **Ambil Break** lalu **End Now** tidak menambah waktu break ke durasi fokus.

### status sesi

#### rules

Status hanya ditentukan oleh durasi fokus aktual.

| Durasi fokus              | Status          |
| ------------------------- | --------------- |
| Kurang dari 5 menit       | Tidak disimpan  |
| 5 sampai sebelum 25 menit | `not finish`    |
| Tepat 25 menit            | `selesai`       |
| Lebih dari 25 menit       | `hyper selesai` |

#### acceptance

- [ ] Sesi 10 menit berstatus `not finish`.
- [ ] Sesi yang ditutup dari break pertama berstatus `selesai`.
- [ ] Sesi yang berlanjut lewat **More Time** berstatus `hyper selesai`.

### input project

#### rules

- Sesi baru memakai project sesi sebelumnya, juga setelah app atau laptop restart.
- Aplikasi menyimpan project terakhir secara lokal.
- Project dapat diganti selama fokus, hyper focus, dan break.
- Project lama dapat dipilih dari daftar.
- Project tidak wajib diisi. Project kosong disimpan sebagai `tanpa project`.

#### acceptance

- [ ] Project terakhir tetap terisi setelah app dibuka ulang.
- [ ] Project lama muncul di daftar pilihan.
- [ ] Sesi dengan project kosong tersimpan sebagai `tanpa project`.

### daftar task

#### rules

- Task bersifat opsional.
- **Enter** memasukkan teks ke daftar, lalu input dikosongkan. Teks kosong diabaikan.
- Daftar tampil dalam kotak, dan setiap task punya tombol **x** untuk menghapusnya.
- Daftar task dapat diubah selama fokus, hyper focus, dan break.
- Teks yang belum di-Enter dibuang saat sesi berakhir.
- Sesi baru dimulai dengan daftar kosong.

#### acceptance

- [ ] **Enter** menambahkan satu task ke daftar.
- [ ] Tombol **x** menghapus task yang dipilih saja.
- [ ] Teks yang belum di-Enter tidak tersimpan.
- [ ] Daftar kosong saat sesi baru dimulai.

### tray dan hotkey

#### rules

- App berjalan di background dengan ikon tray bulat.
- `Ctrl+Alt+P` atau klik notifikasi membuka window app.
- Window berisi timer, input project, input task, daftar task, dan tombol sesuai state.
- Hanya satu instance yang berjalan.

#### acceptance

- [ ] Warna ikon sesuai tabel `states`.
- [ ] `Ctrl+Alt+P` membuka window.
- [ ] Membuka app kedua kali tidak membuat instance baru.

### status bar

#### rules

- Status bar menampilkan status kesiapan PostgreSQL dan pesan log terbaru.
- Semua log `INFO`, `WARNING`, dan `ERROR` yang tercatat aplikasi memperbarui pesan log terbaru.
- Pesan terbaru menggantikan pesan sebelumnya; isi log lengkap tetap tersimpan di file.
- Level warning dan error dibedakan secara visual, dan tooltip menampilkan pesan lengkap jika teks terpotong.

#### acceptance

- [ ] Status PostgreSQL berubah menjadi `ready` atau `unavailable` setelah inisialisasi.
- [ ] Log info, warning, dan error terbaru tampil di status bar.
- [ ] Pesan panjang dapat dibaca penuh melalui tooltip.

### notifikasi

#### rules

- Banner Windows dan suara muncul pada menit ke-25, setiap kelipatan 25 menit fokus, dan saat break habis.
- Banner menit ke-25 memuat **End Now** dan **More Time**.
- Window tidak di-minimize, dan tidak ada popup paksa.
- Mulai menit ke-75: suara berbeda, ikon merah, dan banner bertahan sampai ditutup.
- App tidak mengubah pengaturan Focus Windows.
- Pengguna mematikan **Do not disturb**, aturan otomatisnya, dan **Turn on do not disturb** di Focus secara manual.

#### acceptance

- [ ] Banner dan suara muncul pada menit ke-25 tanpa me-minimize window.
- [ ] Tombol pada banner berfungsi sama dengan tombol di window.
- [ ] Notifikasi menit ke-75 berbeda jelas dari notifikasi biasa.

### penanganan sistem

#### rules

- Lock, sleep, quit, dan shutdown memicu tombol akhiri sesuai state: **Batal**, **Akhiri Sekarang**, atau **End Now**.
- Setelah unlock atau wake, app tetap `IDLE` dan sesi dimulai manual.

#### acceptance

- [ ] Lock pada menit ke-10 menyimpan sesi `not finish`.
- [ ] Sleep saat `HYPER` menyimpan sesi `hyper selesai`.
- [ ] Quit sebelum menit ke-5 tidak menyimpan apa pun.

### penyimpanan database

#### rules

- Setiap sesi disimpan otomatis satu kali saat ditutup.
- App membuat tabel otomatis jika tabel belum ada.
- Data yang gagal disimpan tidak disimpan ulang.
- Kegagalan database tidak menghentikan timer.

#### acceptance

- [ ] Tabel terbuat saat app pertama kali terhubung.
- [ ] Satu sesi menghasilkan tepat satu baris.
- [ ] App tetap berjalan saat PostgreSQL mati, dan error tercatat di log.

### log aktivitas

#### rules

- App mencatat aktivitas sesuai bagian `logging`.

#### acceptance

- [ ] File log dibuat saat app dibuka.
- [ ] File log berganti setiap hari atau saat mencapai 10 MB.
- [ ] Jumlah file log tidak lebih dari 14.
- [ ] Password database tidak muncul di log.

## data

PostgreSQL sudah terpasang di PC. App hanya terhubung, memakai satu tabel `sessions`.

| Kolom                | Tipe      | Isi                            |
| -------------------- | --------- | ------------------------------ |
| `id`                 | `uuid`    | ID unik                        |
| `tanggal`            | `date`    | Tanggal sesi dimulai           |
| `mulai`              | `time`    | Waktu sesi dimulai             |
| `selesai`            | `time`    | Waktu fokus berakhir           |
| `durasi_fokus_detik` | `integer` | Durasi fokus aktual dalam detik |
| `status`             | `text`    | Lihat fitur status sesi        |
| `project`            | `text`    | Nama project                   |
| `tasks`              | `text[]`  | Daftar task                    |

### koneksi database

Konfigurasi koneksi disimpan di `%LOCALAPPDATA%\zidoro\config.json`:

```json
{
  "host": "",
  "port": 5432,
  "database": "",
  "username": ""
}
```

Jika file belum ada, aplikasi membuat template tersebut tanpa menimpa file konfigurasi yang sudah ada. Isi `host`, `database`, dan `username`; aplikasi mencatat error jika nilai wajib kosong atau port di luar rentang 1–65535. Password disimpan sebagai Generic Credential di Windows Credential Manager dengan target `zidoro/postgresql`; password tidak ditulis di file konfigurasi. Akun database memerlukan izin membuat tabel di schema `public`.

Saat aplikasi dibuka, aplikasi membaca konfigurasi, menghubungkan ke PostgreSQL, dan memastikan tabel `public.sessions` tersedia. Kegagalan koneksi dicatat di log tanpa menghentikan aplikasi.

## logging

- Library: Serilog.
- Lokasi: `%LOCALAPPDATA%\zidoro\logs\`.
- Rotasi: harian, maksimal 10 MB per file, menyimpan 14 file.
- Level: `INFO` untuk aktivitas, `WARNING` dan `ERROR` untuk masalah, beserta stack trace.
- Kejadian: app dibuka dan ditutup, perubahan state, tombol, notifikasi, lock dan sleep.
- Kejadian data: task ditambah atau dihapus, project diganti, koneksi dan penyimpanan database.
- Nama project dan teks task ikut dicatat. Password database tidak dicatat.

## open questions

- [asumsi] Project terakhir disimpan di `%LOCALAPPDATA%\zidoro\last-project.txt`.
- [asumsi] Daftar project lama diambil dari database.
- [asumsi] Saat `IDLE`, project dapat diganti dan input task nonaktif.
