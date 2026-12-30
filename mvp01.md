# zidoro MVP 01

## overview

MVP 01 menghasilkan timer Pomodoro fleksibel untuk Windows 11 yang mencatat sesi ke PostgreSQL lokal. Arah, keputusan, dan alasan ada di `project.md`.

Fitur: timer sesi, hyper focus, status sesi, input project, daftar task, tray dan hotkey, status bar, notifikasi, penanganan sistem, penyimpanan database, log aktivitas.

## states

| State   | Arti                    | Ikon tray | Tombol                                                 |
| ------- | ----------------------- | --------- | ------------------------------------------------------ |
| `IDLE`  | Tidak ada sesi          | Hijau     | **Start**                                              |
| `FOCUS` | Fokus sebelum `pomodoro.focus` | Merah | **Batal** selama `pomodoro.cancelTime`, lalu **Akhiri Sekarang** |
| `BREAK` | Break selama `pomodoro.break` | Biru | **End Now**, **More Time** |
| `HYPER` | Fokus melewati `pomodoro.focus` | Ungu | **End Now**, **Ambil Break** |

Pengecualian warna ikon diatur di fitur notifikasi.

## flow

1. **Start** memulai sesi (`FOCUS`).
2. Setelah durasi `pomodoro.focus`, app masuk `BREAK`.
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

- Durasi fokus, break, dan jendela **Batal** dibaca dalam detik dari object `pomodoro` di config.
- Nilai template untuk pengujian: fokus 30 detik, break 10 detik, dan cancel time 5 detik.
- Saat `IDLE`, timer menampilkan durasi fokus yang dikonfigurasi, bukan `00:00`.
- Tidak ada jeda (pause).
- **Batal** menghentikan hitungan, tidak menyimpan apa pun, dan mengembalikan app ke `IDLE`.
- Sesi hanya disimpan jika durasi fokus lebih lama dari `pomodoro.cancelTime`.
- **Akhiri Sekarang** menghentikan hitungan seketika dan menutup sesi.
- Break tidak disimpan dan tidak menentukan waktu selesai sesi.

#### acceptance

- [ ] Timer tetap akurat saat window ditutup ke tray.
- [ ] **Batal** selama `pomodoro.cancelTime` tidak menambah baris di database.
- [ ] **Akhiri Sekarang** setelah `cancelTime` dan sebelum `focus` menyimpan sesi `not finish`.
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

Status ditentukan oleh durasi fokus aktual dibandingkan `pomodoro.cancelTime` dan `pomodoro.focus`.

| Durasi fokus | Status |
| --- | --- |
| Kurang dari atau sama dengan `pomodoro.cancelTime` | Tidak disimpan |
| Lebih dari `pomodoro.cancelTime`, kurang dari `pomodoro.focus` | `not finish` |
| Tepat `pomodoro.focus` | `selesai` |
| Lebih dari `pomodoro.focus` | `hyper selesai` |

#### acceptance

- [ ] Sesi yang melebihi `cancelTime` tetapi belum mencapai `focus` berstatus `not finish` dan disimpan.
- [ ] Sesi yang tidak melebihi `cancelTime` tidak disimpan.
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

- Log memakai `level`, `title`, dan `desc`; status bar hanya menampilkan `title` sebagai kesimpulan.
- Semua log `INFO`, `WARNING`, dan `ERROR` yang tercatat aplikasi memperbarui pesan log terbaru.
- Title terbaru menggantikan title sebelumnya; file log menyimpan title dan desc.
- Warna teks menandakan level, `DEBUG` tidak ditampilkan di status bar, dan tooltip menampilkan desc.

#### acceptance

- [ ] Status PostgreSQL berubah menjadi `ready` atau `unavailable` setelah inisialisasi.
- [ ] Log info, warning, dan error terbaru tampil di status bar.
- [ ] Pesan panjang dapat dibaca penuh melalui tooltip.

### notifikasi

#### rules

- Banner Windows dan suara muncul saat timer fokus berakhir, pada setiap kelipatan durasi `pomodoro.focus` berikutnya, dan saat break habis.
- Jika target fokus tepat pada kelipatan durasi `pomodoro.focus`, tampilkan satu notifikasi fokus saja.
- Notifikasi adalah Windows toast native; klik isi toast membuka window.
- Tombol toast mengikuti tombol yang tersedia pada state sesi; di `BREAK` tersedia **End Now** dan **More Time**.
- Notifikasi saat break habis tidak memiliki aksi sesi karena sesi sudah berakhir.
- Window tidak di-minimize, dan tidak ada popup paksa.
- Notifikasi tetap muncul di setiap kelipatan durasi `pomodoro.focus`. Mulai milestone ke-3 (3x durasi `pomodoro.focus`), notifikasi memakai notif hyper: suara alarm, ikon merah, dan banner bertahan sampai ditutup.
- App tidak mengubah pengaturan Focus Windows.
- Pengguna mematikan **Do not disturb**, aturan otomatisnya, dan **Turn on do not disturb** di Focus secara manual.

#### acceptance

- [ ] Banner dan suara muncul pada kelipatan pertama durasi `pomodoro.focus` tanpa me-minimize window.
- [ ] Klik isi toast membuka window; tombol aksi menjalankan aksi yang sama dengan tombol window.
- [ ] Notifikasi tetap muncul di setiap kelipatan durasi `pomodoro.focus`; mulai milestone ke-3, notifikasi memakai notif hyper.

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

- Sesi dengan durasi fokus lebih besar dari `pomodoro.cancelTime` disimpan otomatis satu kali saat ditutup.
- App membuat tabel otomatis jika tabel belum ada.
- Data yang gagal disimpan tidak disimpan ulang.
- Kegagalan database tidak menghentikan timer.

#### acceptance

- [ ] Tabel terbuat saat app pertama kali terhubung.
- [ ] Satu sesi yang melebihi `pomodoro.cancelTime` menghasilkan tepat satu baris.
- [ ] Sesi yang tidak melebihi `pomodoro.cancelTime` tidak menghasilkan baris.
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

Konfigurasi disimpan di `%LOCALAPPDATA%\zidoro\config.json`:

```json
{
  "database": {
    "host": "",
    "port": 5432,
    "database": "",
    "username": ""
  },
  "pomodoro": {
    "focus": 30,
    "break": 10,
    "cancelTime": 5
  }
}
```

Jika file belum ada, aplikasi membuat template tersebut tanpa menimpa file konfigurasi yang sudah ada. Field koneksi wajib diisi; `pomodoro.focus`, `pomodoro.break`, dan `pomodoro.cancelTime` wajib tersedia dan memakai detik. `focus` harus lebih besar dari `break` dan `cancelTime`; nilai konfigurasi dan hasil validasi dicatat pada level `DEBUG`. Format flat sebelumnya otomatis dimigrasikan ke object `database`, sementara object `pomodoro` ditambahkan dengan nilai template di atas. Password disimpan sebagai Generic Credential di Windows Credential Manager dengan target `zidoro/postgresql`; password tidak ditulis di file konfigurasi. Akun database memerlukan izin membuat tabel di schema `public`.

Saat aplikasi dibuka, aplikasi membaca konfigurasi, menghubungkan ke PostgreSQL, dan memastikan tabel `public.sessions` tersedia. Kegagalan koneksi dicatat di log tanpa menghentikan aplikasi.

## logging

- Library: Serilog.
- Lokasi: `%LOCALAPPDATA%\zidoro\logs\`.
- Rotasi: harian, maksimal 10 MB per file, menyimpan 14 file.
- Level: `DEBUG` untuk konfigurasi Pomodoro, perubahan input project/task, dan event siklus hidup PC; `INFO` untuk aktivitas; `WARNING` dan `ERROR` untuk masalah. Penyimpanan berhasil memakai metadata level aplikasi `SUCCESS` yang diformat `[SUCCESS]` pada log. Setiap event memiliki title ringkas dan desc dengan detail; status bar hanya menampilkan title dengan warna sesuai level.
- Kejadian: app dibuka dan ditutup, perubahan state, tombol, notifikasi, lock/unlock, sleep/wake, quit, dan shutdown.
- Kejadian data: task ditambah atau dihapus, project diganti, koneksi dan penyimpanan database.
- Nama project dan teks task ikut dicatat. Password database tidak dicatat.

## open questions

- [asumsi] Project terakhir disimpan di `%LOCALAPPDATA%\zidoro\last-project.txt`.
- [asumsi] Daftar project lama diambil dari database.
- [asumsi] Saat `IDLE`, project dapat diganti dan input task nonaktif.
