# project-mvp01: zidoro (Pomodoro untuk Windows 11)

Dokumen ini adalah acuan untuk Copilot dalam membangun **MVP 01**. Ikuti isinya apa adanya. Jika ada hal yang tidak tercakup atau bertentangan, **tanyakan dulu, jangan menebak**.

## 0. Cara bekerja (untuk Copilot)

- Pemilik project baru belajar .NET (sebelumnya Python dan Next.js). Jelaskan singkat dalam bahasa Indonesia setiap konsep .NET/WPF baru yang dipakai.
- Kerjakan **per tahap** (bagian 13). Setelah tiap tahap, pastikan project bisa di-build dan dijalankan, lalu berhenti dan laporkan apa yang bisa diuji.
- Jangan menambah fitur di luar dokumen ini. Daftar yang sengaja ditunda ada di bagian 14.
- Pilih solusi paling sederhana. Hindari framework atau pola berat yang tidak diminta.
- Nama kelas, method, dan variabel memakai bahasa Inggris. Komentar singkat boleh bahasa Indonesia.
- Tanda **[asumsi]** berarti keputusan yang diambil untuk implementasi dan belum dikonfirmasi pemilik. Sebutkan bila ada yang ternyata bermasalah.

## 1. Konteks dan stack

- **Nama project:** `zidoro`. Project WPF sudah dibuat, dengan sedikit kode latihan di dalamnya. Kode latihan boleh diganti atau dihapus setelah konfirmasi.
- **Target:** Windows 11 saja.
- **Stack:** C# di atas **.NET 10**, **WPF**, dikembangkan di **VS Code** dengan .NET 10 SDK.
- **UI:** satu window (`MainWindow`) tanpa `Page` atau `Frame`.
- **Hindari:** Windows App SDK dan WinUI. Aplikasi ini WPF biasa.
- Package NuGet tambahan boleh dipakai bila perlu. Jelaskan pilihannya dan pilih yang aktif dipelihara.

## 2. Gambaran aplikasi

Aplikasi Pomodoro fleksibel yang berjalan di background dengan ikon tray.

- Fokus 25 menit, lalu break 5 menit.
- Break bisa dilewati sehingga sesi masuk mode **hyper focus**.
- Setiap sesi punya project, judul, dan note yang bisa ditulis selama sesi berjalan.
- Sesi disimpan ke file CSV lokal, hanya untuk dilihat.

## 3. Istilah

- **Sesi:** satu waktu fokus yang tidak terputus, dari **Start** sampai sesi ditutup. Satu sesi = satu project, satu judul, satu note, satu baris CSV. Sesi tetap satu sesi apakah berhenti sebelum 25 menit, tepat 25 menit, atau lebih. Pembedanya adalah **status**. Fokus di bawah 5 menit **tidak dihitung** sebagai sesi.
- **Break:** selang kosong. Tidak punya judul, note, atau baris CSV. **Break yang selesai atau diakhiri berarti sesi ditutup.**
- **Judul:** garis besar pekerjaan.
- **Task / poin:** hal kecil yang mendukung judul, ditulis sebagai poin di note. Poin adalah aktivitas yang dilakukan.
- **Project:** kelompok banyak judul.
- **Waktu fokus (f):** menit sejak sesi dimulai sampai saat yang sedang dibahas. Karena sesi tidak terputus, f adalah waktu nyata sejak Start.

## 4. State dan tombol

| State   | Arti                      | Ikon tray   | Tombol di window                                      |
| ------- | ------------------------- | ----------- | ----------------------------------------------------- |
| `IDLE`  | Tidak dalam mode pomodoro | Bulat hijau | **Start**                                             |
| `FOCUS` | Fokus sebelum 25 menit    | Bulat merah | **Batal** jika f < 5, **Akhiri Sekarang** jika f >= 5 |
| `BREAK` | Break 5 menit             | Bulat biru  | **End Now**, **More Time**                            |
| `HYPER` | Fokus melewati 25 menit   | Bulat ungu  | **Ambil Break**                                       |

Ikon tray berupa bulatan berwarna sederhana, digambar lewat kode atau file ikon kecil.

## 5. Alur

1. **Start** di `IDLE` memulai sesi dan masuk `FOCUS`. Judul dan note kosong, project mengikuti sesi sebelumnya.
2. Pada **f = 25**: tampilkan banner notifikasi dan putar suara, lalu langsung masuk `BREAK` selama 5 menit. Banner berisi tombol **End Now** dan **More Time**, yang juga ada di window. Window **tidak** di-minimize dan tidak ada popup paksa.
3. Di `BREAK`:
   - **End Now:** sesi ditutup, kembali ke `IDLE`.
   - **More Time:** masuk `HYPER`. Sesi yang sama berlanjut, dan waktu break yang sudah berjalan terhitung sebagai fokus.
   - Break 5 menit habis tanpa aksi: sesi ditutup, kembali ke `IDLE`.
4. Di `HYPER`, tampilkan banner dan suara setiap **kelipatan 25 menit** nilai f (50, 75, 100, dan seterusnya).
5. **Ambil Break** di `HYPER` masuk `BREAK` 5 menit dengan pilihan yang sama seperti langkah 3. **[asumsi]**
6. Tidak ada fitur jeda.

## 6. Mengakhiri sesi

Waktu fokus berakhir pada:

- Saat **Akhiri Sekarang** ditekan di `FOCUS`.
- Saat `BREAK` dimulai (untuk End Now, break habis, lock, sleep, quit, atau shutdown yang terjadi di `BREAK`). **[asumsi]** Karena break kosong, selang break tidak masuk durasi fokus.

### Tabel hasil

| State saat kejadian                 | Kejadian                                                               | Hasil                                |
| ----------------------------------- | ---------------------------------------------------------------------- | ------------------------------------ |
| `FOCUS`, f < 5                      | Batal, lock, sleep, quit, shutdown                                     | **Tidak dicatat**, kembali ke `IDLE` |
| `FOCUS`, 5 <= f < 25                | Akhiri Sekarang, quit, shutdown                                        | Status `ended manual`                |
| `FOCUS`, 5 <= f < 25                | Lock atau sleep                                                        | Status `ended by sleep or lock`      |
| `BREAK` (belum pernah hyper)        | End Now, break habis, lock, sleep, quit, shutdown                      | Status `selesai`                     |
| `HYPER`, atau `BREAK` setelah hyper | Ambil Break lalu End Now/break habis, End, lock, sleep, quit, shutdown | Status `hyper focus`                 |

Aturan penting:

- Setelah f mencapai 25, status **tidak pernah** menjadi `ended manual` atau `ended by sleep or lock`.
- Sesi yang pernah masuk `HYPER` selalu berstatus `hyper focus`.
- Setelah sesi ditutup oleh lock atau sleep, aplikasi tetap `IDLE`. Pemilik membuka dan memulai lagi secara manual. Tidak ada popup saat unlock.
- Saat quit atau shutdown, app tidak boleh menunggu input.

### Judul wajib

- Judul wajib diisi sebelum menekan **Akhiri Sekarang** atau **End Now**. Jika kosong, tombol tidak menyelesaikan sesi sampai judul terisi. Jika tombol ditekan dari banner dan judul kosong, buka window dan arahkan fokus ke kolom judul.
- Break 5 menit habis dan judul masih kosong: simpan sebagai `(tanpa judul)`.
- Sesi terputus oleh sistem (lock, sleep, quit, shutdown, crash) dan judul kosong: simpan sebagai `(tanpa judul)`.
- Note selalu opsional.

## 7. Project, judul, dan note

- Window punya tiga isian: **project**, **judul**, **note**.
- Isian bisa diubah **kapan saja** selama sesi berjalan, termasuk saat `BREAK` sebelum sesi ditutup.
- **Judul dan note** selalu kosong di sesi baru.
- **Project** mengikuti sesi sebelumnya otomatis, juga setelah app ditutup atau laptop restart. Simpan nilai terakhir di file pengaturan kecil, misalnya `%AppData%\Pomodoro\state.json`. **[asumsi]**
- Project boleh kosong (misalnya pemakaian pertama).
- Daftar project lama untuk dipilih (isian berupa dropdown yang tetap bisa diketik), diambil dari data CSV. Disarankan, boleh ditunda ke tahap akhir.
- Note berupa input **multi-baris**. Satu poin per baris, diawali `- `.
- Simpan isi otomatis saat diketik (debounce sekitar 1 sampai 2 detik) agar tidak hilang saat crash. Disarankan.

## 8. Window, tray, hotkey, instance

- **Tutup window (X) = sembunyikan ke tray**, bukan keluar. Keluar lewat menu tray **Quit**.
- **Menu tray:** Buka, Buka File Data, Quit.
- **Window:** menampilkan state, timer, tiga isian, tombol sesuai state, dan tombol **Buka File Data** (membuka `sessions.csv` dengan program bawaan; jika file belum ada, beri pesan yang ramah).
- **Global hotkey `Ctrl+Alt+P`:** membuka dan menampilkan window ke depan. Jika hotkey sudah dipakai app lain, beri tahu pengguna dengan jelas.
- **Satu instance:** membuka app kedua tidak membuat instance baru, tetapi menampilkan window instance yang berjalan.
- Timer harus **akurat meski window tersembunyi**. Hitung dari selisih waktu nyata (waktu mulai dan waktu sekarang), jangan dari jumlah tick, supaya tidak melenceng.

## 9. Notifikasi dan suara

- Notifikasi **banner Windows** (toast). Jangan membuka notification center.
- Banner muncul pada f = 25, setiap kelipatan 25 menit di `HYPER`, dan saat break habis.
- Banner pada f = 25 memuat tombol **End Now** dan **More Time**. Klik badan banner membuka window. Banner di `HYPER` boleh memuat tombol **Ambil Break**.
- Dari f = 75 ke atas, notifikasi dibuat **lebih kontras**: suara berbeda, ikon merah, dan banner tidak hilang sendiri sampai ditutup.
- Pilih library notifikasi yang mendukung tombol dan penanganan klik untuk aplikasi WPF yang **tidak dikemas** (unpackaged). Jelaskan pilihan dan keterbatasannya sebelum memakai.
- Suara: pakai suara bawaan Windows atau file `.wav` kecil. Perlu dua suara: biasa dan kontras.

## 10. Lock dan sleep

- Deteksi **lock sesi** dan **sleep** memakai notifikasi sistem dari Windows (misalnya `SystemEvents.SessionSwitch` dan `SystemEvents.PowerModeChanged`).
- Lock atau sleep diperlakukan sesuai tabel di bagian 6.
- Sebagai pengaman, jika timer mendeteksi lompatan waktu tidak wajar (misalnya laptop tertidur tanpa event), tangani sama seperti sleep.
- Perilaku bisa berbeda di laptop dengan Modern Standby, jadi bagian ini harus diuji di perangkat pemilik.

## 11. Penyimpanan data

- File: `sessions.csv` di folder `Pomodoro` dalam folder **Documents** pengguna. Ambil lokasinya lewat API folder khusus Windows (jangan menulis path tetap, karena Documents bisa dialihkan ke OneDrive). Buat folder dan file otomatis, lengkap dengan baris header.
- Format: pemisah `;`, UTF-8 dengan BOM, nilai yang berisi `;`, tanda kutip, atau baris baru di-escape sesuai standar CSV.
- **Satu baris per sesi.** Baris dibuat saat f mencapai 5 menit dengan status sementara `berjalan`, lalu diperbarui sampai sesi ditutup. **[asumsi]** Jika app dimulai dan menemukan baris `berjalan` (karena crash), ubah menjadi `ended manual`. **[asumsi]**
- Jika file terkunci (misalnya sedang dibuka di Excel), **jangan hilangkan data**: simpan di antrean, coba lagi berkala, dan tulis setelah file bisa diakses.
- Tulis dengan aman (misalnya tulis ke file sementara lalu ganti) agar file tidak rusak jika app mati di tengah penulisan.

| Kolom                | Isi                                                                                        |
| -------------------- | ------------------------------------------------------------------------------------------ |
| `id`                 | ID unik sesi                                                                               |
| `tanggal`            | `YYYY-MM-DD` (tanggal mulai)                                                               |
| `mulai`              | `HH:MM:SS`                                                                                 |
| `selesai`            | `HH:MM:SS` (waktu fokus berakhir, lihat bagian 6)                                          |
| `durasi_fokus_menit` | Bilangan bulat menit, dibulatkan ke terdekat. **[asumsi]**                                 |
| `status`             | `selesai`, `hyper focus`, `ended manual`, `ended by sleep or lock` (sementara: `berjalan`) |
| `project`            | Nama project                                                                               |
| `judul`              | Judul sesi                                                                                 |
| `note`               | Poin aktivitas                                                                             |

## 12. Arsitektur

Pisahkan menjadi tiga lapisan agar MVP 02 (database, server) dan MVP 03 (MQTT, ESP32) bisa ditambahkan tanpa membongkar logika:

1. **Core** (tanpa unsur UI): mesin state sesi dan timer. Semua aturan di bagian 4 sampai 6 ada di sini. Waktu diambil lewat antarmuka jam (`IClock`) agar bisa diuji dengan jam palsu.
2. **Penyimpanan:** antarmuka penyimpanan sesi (misalnya `ISessionStore`), dengan implementasi CSV. MVP 02 akan menambah implementasi database.
3. **Pemicu dan tampilan:** `MainWindow`, tray, hotkey, notifikasi, deteksi lock/sleep. Semuanya hanya memberi perintah ke Core (Start, End, MoreTime, TakeBreak, Cancel) dan menampilkan state-nya. Core mengirim event saat state berubah, sehingga pemicu baru (seperti MQTT) tinggal berlangganan.

Aturan:

- `MainWindow` tidak berisi logika aturan sesi.
- Tombol window, tombol banner, tray, dan hotkey memanggil perintah yang sama.
- Durasi (25 menit, 5 menit, ambang 5 menit, kelipatan 25 menit) ada di satu tempat konfigurasi.
- **Mode uji:** sediakan cara mengubah semua durasi menjadi detik (misalnya 25 detik, 5 detik, ambang 5 detik, kelipatan 25 detik), lewat konfigurasi build Debug atau file pengaturan. Tanpa ini, menguji hyper focus sampai menit ke-75 terlalu lama.
- Disarankan: proyek uji kecil (xUnit) untuk mesin state, terutama tabel di bagian 6.

## 13. Tahap pengerjaan

1. **Persiapan:** pastikan project `zidoro` bisa di-build dan dijalankan. Bersihkan atau pisahkan kode latihan setelah konfirmasi.
2. **Uji bagian berisiko** dalam percobaan kecil terpisah: (a) banner dengan tombol dan penanganan klik, (b) deteksi lock dan sleep, (c) hotkey global. Laporkan hasilnya sebelum lanjut.
3. **Core:** mesin state dan timer dengan mode uji, plus pengujian untuk tabel bagian 6.
4. **Window utama:** tiga isian, timer, tombol sesuai state, terhubung ke Core.
5. **CSV:** penyimpanan, pembuatan baris di menit ke-5, pembaruan, antrean saat file terkunci, tombol Buka File Data.
6. **Tray, hotkey, satu instance,** serta perilaku tutup ke tray.
7. **Notifikasi dan suara,** termasuk versi kontras di f >= 75 dan tombol di banner.
8. **Lock, sleep, quit, shutdown** sesuai tabel.
9. **Pengecekan akhir** terhadap kriteria penerimaan dan **daftar pengaturan Windows** di bagian 15.

## 14. Di luar MVP 01 (jangan dikerjakan)

- Fitur jeda.
- Database, SQLite, atau server.
- MQTT, ESP32, lampu indikator.
- Dashboard, tampilan bergaya Git, ekstraksi poin, manajemen project.
- Pengecualian aplikasi atau minimize window.
- Auto-start saat Windows menyala.
- Layar pengaturan, long break, durasi yang bisa diubah pengguna.
- Installer dan penandatanganan aplikasi.
- Mengendalikan fitur Focus bawaan Windows lewat kode.

## 15. Pengaturan Windows (manual, satu kali)

App tidak mematikan fitur Focus Windows. Pemilik mengaturnya sendiri:

1. **Settings > System > Notifications:** matikan **Do not disturb** dan aturan otomatisnya.
2. **Settings > System > Focus:** matikan opsi yang mengaktifkan do not disturb otomatis.
3. Jangan memulai focus session dari aplikasi Clock.

## 16. Kriteria penerimaan

- [ ] Timer akurat meski window tersembunyi di tray.
- [ ] `Start` memulai sesi dan ikon tray menjadi merah.
- [ ] Batal sebelum menit ke-5 tidak menghasilkan baris CSV.
- [ ] Akhiri Sekarang pada menit 5 sampai 25 menghentikan hitungan seketika, menuntut judul, dan menyimpan status `ended manual`.
- [ ] Pada f = 25 muncul banner dan suara, window tidak di-minimize, dan break 5 menit berjalan.
- [ ] End Now, More Time, dan break habis menghasilkan perilaku sesuai bagian 5.
- [ ] More Time menghasilkan status `hyper focus`, dengan banner di f = 50, 75, 100, dan seterusnya.
- [ ] Banner f >= 75 jelas berbeda dari banner biasa.
- [ ] Ambil Break di hyper berjalan sesuai bagian 5.
- [ ] Judul dan note bisa diubah selama sesi, termasuk saat break.
- [ ] Sesi tidak bisa diakhiri lewat tombol app jika judul kosong; break habis dengan judul kosong tersimpan sebagai `(tanpa judul)`.
- [ ] Lock dan sleep menghasilkan status yang benar menurut tabel bagian 6.
- [ ] Project mengikuti sesi sebelumnya, juga setelah app dibuka ulang.
- [ ] Setiap sesi tercatat tepat satu baris, dan data tidak hilang saat CSV terbuka di Excel.
- [ ] `Ctrl+Alt+P` membuka window, dan membuka app kedua tidak membuat instance baru.
- [ ] Mode uji berfungsi.

---

## Catatan: MVP berikutnya (hanya konteks, jangan dikerjakan)

- **MVP 02:** database lokal dan sinkronisasi ke server. Konsep seperti Git: **project (branch) → judul → task (poin di note)**. Dashboard bergaya GitKraken atau Tower dan ekstraksi poin dari note.
- **MVP 03:** app harus bisa mengirim pesan **MQTT**. Start/stop dari tombol ESP32. Lampu indikator: merah fokus, biru break, hijau free. Disarankan MQTT dua arah (status keluar, tombol masuk) dengan broker.
