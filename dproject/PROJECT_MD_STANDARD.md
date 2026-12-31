# Standar Dokumentasi `project.md`

Dokumen ini mendefinisikan struktur, aturan penulisan, dan template baku `project.md`. Tujuannya menjaga spesifikasi proyek konsisten, mudah diduplikasi, jelas dibaca manusia, dan akurat saat dijadikan konteks AI melalui MCP di VS Code.

## 1. Prinsip Dasar

- `project.md` menjawab **apa** dan **mengapa**: arah, keputusan, status, dan riwayat.
- Detail **bagaimana tepatnya** berada di `mvpXX.md`.
- Bagian `current` adalah satu-satunya tempat untuk kondisi yang berlaku sekarang.
- Bagian `project` adalah riwayat. Isinya tidak dibaca ulang untuk mengetahui kondisi terkini.
- Setiap revisi hanya mencatat perubahan (delta), lalu `current` diperbarui.
- `rev-XX` wajib dibuat jika fitur, keputusan, batasan, atau scope berubah.
- Perbaikan bug tanpa perubahan spesifikasi tidak membuat `rev-XX`.
- Header berurutan tanpa lompatan level, dan berhenti di level `####`.
- Semua isi ditulis sebagai bullet. Tabel hanya boleh di `## overview`.
- Nama header dan label baku memakai bahasa Inggris. Isi poin memakai bahasa Indonesia.
- Hal yang belum dikonfirmasi pemilik proyek tidak masuk `project.md`.

## 2. Peran File

| File                     | Isi                                                                                                       | Gaya penulisan                         |
| ------------------------ | --------------------------------------------------------------------------------------------------------- | -------------------------------------- |
| `project.md`             | Arah besar, kondisi berlaku, keputusan, riwayat revisi, pencapaian MVP                                    | Bullet singkat                         |
| `mvpXX.md`               | Spesifikasi rinci satu MVP: alur, aturan, tabel state, format data, kriteria penerimaan (wajib per fitur) | Bebas: tabel dan paragraf pendek boleh |
| `mvpXX-step.md`          | Tahap pengerjaan satu MVP beserta status tiap tahap                                                       | Checklist                              |
| `PROJECT_MD_STANDARD.md` | Standar ini                                                                                               | Dokumen acuan                          |

Aturan batas antar file:

- Aturan rinci (tabel state, format data, alur langkah) tetap di `mvpXX.md`.
- `project.md` hanya merangkum dan merujuk ke `mvpXX.md`.
- Tanda `[asumsi]` hanya boleh ada di `mvpXX.md`, tidak di `project.md`.
- Jika `project.md` dan `mvpXX.md` bertentangan, berhenti dan tanyakan kepada pemilik proyek.
- Setiap fitur diberi penanda MVP, misalnya `(mvp01)`, agar terlihat milik MVP mana.

## 3. Aturan Penulisan Poin

- Satu poin berisi satu fakta atau satu keputusan.
- Panjang poin maksimal sekitar 20 kata.
- Sebut subjek secara eksplisit. Hindari "itu", "ini", "tersebut", dan "hal ini".
- Poin harus bisa dipahami tanpa membaca poin di atasnya, karena AI sering membaca file per potongan.
- Sub-poin maksimal satu tingkat.
- Gunakan kalimat aktif dan konkret. Sertakan satuan pada angka (menit, MB, detik).
- Tulis istilah khusus persis seperti di `glossary`.
- Dilarang memakai paragraf.

Contoh:

- Kurang baik: `Itu akan dihitung setelah beberapa lama.`
- Baik: `Aplikasi menutup sesi fokus setelah break 5 menit habis.`

## 4. Struktur dan Level Header

| Level  | Peran                 | Isi                                                                                                                                                                                          |
| ------ | --------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `#`    | Judul proyek          | Nama proyek, satu kali di paling atas                                                                                                                                                        |
| `##`   | Bagian utama          | `overview`, `files`, `glossary`, `current`, `project`, `chronicle` (urutan tetap)                                                                                                            |
| `###`  | Sub-bagian atau versi | Di `current`: `features`, `decisions`, `constraints`, `rejected`, `out-of-scope`. Di `project`: `initial (YYYY-MM-DD)`, `rev-XX (YYYY-MM-DD)`. Di `chronicle`: `mvpXX (selesai: YYYY-MM-DD)` |
| `####` | Kelompok isi versi    | `feature`, `feature explanation`                                                                                                                                                             |

Topik teknis di `feature explanation` ditulis sebagai bullet bertanda tebal, dengan sub-poin di bawahnya. Level header tidak ditambah.

## 5. Aturan per Bagian

### `## overview`

- Berisi satu tabel dengan kolom `Field` dan `Detail`.
- Baris wajib: `Problem`, `Target User`, `Solution`, `Tech Stack`, `Status`, `Active Revision`.
- Nilai `Status`: `Planning`, `In Progress`, atau `Maintenance`.
- Perbarui `Active Revision` setiap kali menambah `### rev-XX`.
- Sebelum ada `rev-XX`, `Active Revision` diisi `initial (YYYY-MM-DD)`.

### `## files`

- Daftar file dokumentasi proyek ini, satu bullet per file.
- Format poin: `` `nama-file.md`: peran singkat ``.

### `## glossary`

- Format poin: `istilah: definisi dalam satu kalimat`.
- Tambahkan istilah saat pertama kali dipakai di dokumen.
- Perubahan definisi dicatat sebagai `[MOD]` di revisi terkait.

### `## current`

Snapshot kondisi yang berlaku sekarang. Diperbarui pada setiap revisi.

#### `### features`

- Format poin: `[status] (mvpXX) nama fitur: penjelasan singkat`.
- Nilai `status`: `planned`, `doing`, `done`.
- `planned`: tahap pengerjaan fitur belum dimulai.
- `doing`: tahap pertama fitur di `mvpXX-step.md` sudah dimulai.
- `done`: semua kriteria penerimaan fitur di `mvpXX.md` sudah lolos.
- Fitur `done` yang direvisi dan butuh pengerjaan ulang kembali ke `planned`.
- Penanda MVP fitur yang direvisi diubah ke MVP yang mengerjakan revisi.
- Hanya fitur yang berlaku. Fitur dihapus pindah ke `rejected`, fitur ditunda pindah ke `out-of-scope`.

#### `### decisions`

- Format poin: `topik: keputusan yang berlaku`.
- Setiap keputusan wajib punya sub-poin `alasan:`.

#### `### constraints`

- Berisi batasan tetap proyek, misalnya platform, keamanan, dan performa.
- Format poin: `topik: batasan yang berlaku`, dengan sub-poin `alasan:`.
- Jika belum ada batasan, tulis satu poin `belum ada`.

#### `### rejected`

- Berisi opsi atau fitur yang ditolak atau dihapus permanen, bukan yang ditunda.
- Format poin: `opsi: apa yang ditolak`, dengan sub-poin `alasan:`.
- Tujuannya mencegah desain lama dihidupkan kembali.

#### `### out-of-scope`

- Berisi hal yang sengaja ditunda atau tidak dikerjakan.
- Format poin: `(mvpXX atau tanpa MVP) hal yang ditunda`.

### `## project`

Riwayat perubahan. Format tanggal ISO `YYYY-MM-DD`.

#### `### initial (YYYY-MM-DD)`

- Mencatat kondisi awal proyek dan tidak diubah setelah dibuat (kecuali salah ketik).
- `#### feature`: daftar fitur awal, satu bullet pendek per fitur, dengan penanda `(mvpXX)`.
- `#### feature explanation`: satu bullet tebal per topik, dengan sub-poin keputusan teknis.
- Keputusan teknis penting wajib punya sub-poin `alasan:`.

#### `### rev-XX (YYYY-MM-DD)`

- Penomoran dua digit: `rev-01`, `rev-02`, dan seterusnya.
- Mencatat **hanya yang berubah**. Fitur yang tidak berubah tidak disalin.
- `#### feature` memakai label di awal setiap poin:
  - `[ADD]` untuk fitur atau komponen baru.
  - `[MOD]` untuk yang diubah, ditulis dengan pola `dari X menjadi Y`.
  - `[REM]` untuk yang dihapus.
- Label `[ADD]`, `[MOD]`, dan `[REM]` hanya wajib di `#### feature`.
- Fitur yang pindah MVP ditulis `[MOD] (mvp02) fitur: dari mvp01 menjadi mvp02`.
- Fitur yang ditunda tanpa MVP ditulis `[MOD] fitur: dari mvp01 menjadi out-of-scope`.
- `#### feature` boleh dihilangkan jika hanya keputusan, batasan, atau scope yang berubah.
- `#### feature explanation` wajib memuat sub-poin `alasan:` pada setiap topik yang berubah.

### `## chronicle`

- Arsip pencapaian aktual, diisi **hanya setelah satu MVP benar-benar selesai**.
- Entri memakai `### mvpXX (selesai: YYYY-MM-DD)`.
- Isi entri: poin `referensi: mvpXX.md` dan daftar fitur yang benar-benar tercapai.
- Fitur yang batal atau ditunda tidak dimasukkan.
- Entri `chronicle` yang sudah ditulis tidak diubah oleh revisi berikutnya.
- Sebelum ada MVP selesai, bagian ini hanya berisi satu poin `belum ada MVP yang selesai`.

## 6. Prosedur Membuat Revisi

Lakukan berurutan setiap ada perubahan:

1. Tambahkan `### rev-XX (YYYY-MM-DD)` di akhir `## project`.
2. Perbarui `## current` agar sama dengan hasil akhir setelah perubahan.
3. Pindahkan fitur dihapus ke `### rejected` dan fitur ditunda ke `### out-of-scope`.
4. Perbarui `Active Revision` di `## overview`.
5. Perbarui `## glossary` jika ada istilah baru atau berubah.
6. Perbarui `mvpXX.md` jika detail rinci berubah.

Saat menutup satu MVP, lakukan berurutan:

1. Periksa setiap fitur MVP terhadap kriteria penerimaan di `mvpXX.md`.
2. Ubah status fitur yang lolos menjadi `done` di `current`.
3. Pindahkan fitur yang belum lolos ke MVP berikutnya atau `out-of-scope`.
4. Catat setiap perpindahan fitur sebagai `[MOD]` di `rev-XX` baru.
5. Perbarui `Active Revision` jika ada `rev-XX` baru.
6. Tambahkan entri di `## chronicle` setelah pemilik proyek mengonfirmasi MVP selesai.
7. Perbarui `Status` di `## overview` bila perlu.

## 7. Template

### 7.1 Template awal proyek

Salin ke `project.md` pada proyek baru:

```markdown
# [Nama Proyek]

## overview

| Field           | Detail                                     |
| --------------- | ------------------------------------------ |
| Problem         | [Masalah utama yang diselesaikan]          |
| Target User     | [Pengguna utama produk]                    |
| Solution        | [Pendekatan atau bentuk produk]            |
| Tech Stack      | [Bahasa, framework, database, tools utama] |
| Status          | [Planning / In Progress / Maintenance]     |
| Active Revision | initial (YYYY-MM-DD)                       |

## files

- `project.md`: arah, kondisi berlaku, keputusan, dan riwayat proyek
- `mvp01.md`: spesifikasi rinci MVP 01
- `mvp01-step.md`: tahap pengerjaan MVP 01

## glossary

- [istilah]: [definisi satu kalimat]

## current

### features

- [planned] (mvp01) [nama fitur]: [penjelasan singkat]

### decisions

- [topik]: [keputusan yang berlaku]
  - alasan: [mengapa keputusan ini diambil]

### constraints

- [topik]: [batasan yang berlaku]
  - alasan: [mengapa batasan ini ada]

### rejected

- belum ada

### out-of-scope

- (mvp02) [hal yang ditunda]

## project

### initial (YYYY-MM-DD)

#### feature

- (mvp01) [fitur 1]
- (mvp01) [fitur 2]

#### feature explanation

- **[topik 1, mis. penyimpanan data]**
  - [keputusan teknis 1]
  - alasan: [mengapa]
- **[topik 2, mis. tampilan]**
  - [keputusan teknis 1]

## chronicle

- belum ada MVP yang selesai
```

### 7.2 Template revisi

Tambahkan di akhir `## project`, lalu ikuti prosedur di Bagian 6:

```markdown
### rev-01 (YYYY-MM-DD)

#### feature

- [REM] (mvpXX) [fitur yang dihapus]
- [ADD] (mvpXX) [fitur yang ditambah]
- [MOD] (mvpXX) [fitur]: dari [kondisi lama] menjadi [kondisi baru]

#### feature explanation

- **[topik yang berubah]**
  - alasan: [mengapa perubahan ini dilakukan]
  - [detail perubahan 1]
  - [detail perubahan 2]
```

## 8. Contoh Ringkas

Contoh `project.md` setelah satu revisi. Perhatikan bahwa `current` mencerminkan hasil akhir revisi.

```markdown
# Focus Timer App

## overview

| Field           | Detail                                                  |
| --------------- | ------------------------------------------------------- |
| Problem         | Sesi fokus kerja sering terganggu dan sulit dicatat     |
| Target User     | Pekerja yang bekerja sendiri di komputer                |
| Solution        | Aplikasi desktop ringan dengan timer fokus dan log sesi |
| Tech Stack      | TypeScript, SQLite                                      |
| Status          | In Progress                                             |
| Active Revision | rev-01 (2026-12-31)                                     |

## files

- `project.md`: arah, kondisi berlaku, keputusan, dan riwayat proyek
- `mvp01.md`: spesifikasi rinci MVP 01
- `mvp01-step.md`: tahap pengerjaan MVP 01

## glossary

- sesi: satu periode fokus yang dicatat sebagai satu baris data

## current

### features

- [doing] (mvp01) countdown realtime: menampilkan sisa waktu fokus
- [planned] (mvp01) popup dalam aplikasi: modal kecil saat sesi berakhir
- [planned] (mvp01) log sesi: menyimpan setiap sesi ke SQLite

### decisions

- penyimpanan: aplikasi memakai SQLite lokal
  - alasan: data hanya dipakai di satu perangkat
- pemberitahuan: sesi berakhir ditandai popup dalam aplikasi
  - alasan: notifikasi sistem sering terlewat saat mode Do Not Disturb

### constraints

- platform: aplikasi berjalan di Windows
  - alasan: pengguna utama bekerja di Windows

### rejected

- notifikasi sistem: toast Windows saat sesi berakhir
  - alasan: tidak muncul saat mode Do Not Disturb aktif

### out-of-scope

- (mvp02) sinkronisasi data ke server

## project

### initial (2026-12-30)

#### feature

- (mvp01) countdown realtime
- (mvp01) notifikasi sistem
- (mvp01) log sesi

#### feature explanation

- **database**
  - aplikasi memakai SQLite lokal
  - format data sesi dirinci di `mvp01.md`
  - alasan: data hanya dipakai di satu perangkat
- **notifikasi sistem**
  - aplikasi mengirim toast notification saat sesi berakhir

### rev-01 (2026-12-31)

#### feature

- [REM] (mvp01) notifikasi sistem
- [ADD] (mvp01) popup dalam aplikasi

#### feature explanation

- **popup dalam aplikasi**
  - alasan: notifikasi sistem sering terlewat saat mode Do Not Disturb
  - popup berupa modal kecil di tengah jendela
  - popup memiliki tombol selesai dan istirahat

## chronicle

- belum ada MVP yang selesai
```

## 9. Checklist Konsistensi

Periksa sebelum commit atau sebelum sesi AI:

- [ ] Hanya ada satu `#` judul proyek.
- [ ] Urutan bagian `##` sesuai Bagian 4.
- [ ] Tidak ada lompatan level header, dan tidak ada header di bawah level `####`.
- [ ] Semua isi berupa bullet, dan tabel hanya ada di `overview`.
- [ ] Setiap poin berisi satu fakta, maksimal sekitar 20 kata, dengan subjek jelas.
- [ ] `Active Revision` cocok dengan `### rev-XX` terakhir, atau `initial` jika belum ada revisi.
- [ ] `## current` sesuai hasil akhir revisi terakhir.
- [ ] Fitur `[REM]` ada di `rejected` dan tidak ada di `current.features`.
- [ ] Fitur yang ditunda ada di `out-of-scope`, bukan di `rejected`.
- [ ] Setiap fitur `done` sudah lolos kriteria penerimaan di `mvpXX.md`.
- [ ] MVP yang sudah ditutup tidak punya fitur `planned` atau `doing`.
- [ ] Setiap poin di `#### feature` pada `rev-XX` memakai `[ADD]`, `[MOD]`, atau `[REM]`, dan `[MOD]` memakai pola `dari X menjadi Y`.
- [ ] Setiap topik yang berubah punya sub-poin `alasan:`.
- [ ] Setiap fitur punya penanda `(mvpXX)`, kecuali fitur di `out-of-scope` tanpa MVP.
- [ ] `## chronicle` hanya berisi MVP yang sudah selesai.
- [ ] Tidak ada `[asumsi]` di `project.md`.

## 10. Aturan Pendamping untuk AI / MCP di VS Code

Tambahkan blok berikut ke file instruksi AI repositori (misalnya `.github/copilot-instructions.md`):

```markdown
- Saat membaca `project.md`, baca `## current` lebih dulu untuk mengetahui kondisi yang berlaku.
- Gunakan `### rev-XX` terbaru hanya untuk konteks perubahan, dan jangan menyusun ulang kondisi dari `initial` dan revisi.
- Jangan menghidupkan kembali item di `### rejected` atau `### out-of-scope` tanpa izin pengguna.
- Saat memperbarui `project.md`, ikuti prosedur revisi di `PROJECT_MD_STANDARD.md` Bagian 6.
- Jangan mengubah isi `### initial` dan jangan menyalin fitur yang tidak berubah ke revisi baru.
- Ambil detail rinci dari `mvpXX.md`. Jika bertentangan dengan `project.md`, berhenti dan tanyakan.
- Tulis poin sesuai aturan Bagian 3 `PROJECT_MD_STANDARD.md`.
- Jangan memasukkan fitur atau keputusan yang belum dikonfirmasi pengguna, dan jangan menulis `[asumsi]` di `project.md`.
- Patuhi `### constraints` saat mengusulkan atau menulis kode.
- Ubah status fitur menjadi `done` hanya jika kriteria penerimaan sudah lolos.
- Hanya tambahkan entri ke `## chronicle` jika pengguna mengonfirmasi MVP telah selesai.
```

## 11. Standar `mvpXX.md`

`mvpXX.md` menjelaskan **apa** yang dibuat pada satu MVP beserta aturannya.

### Struktur (urutan tetap)

| Header              | Isi                                                             |
| ------------------- | --------------------------------------------------------------- |
| `# [Proyek] MVP XX` | Judul, satu kali di paling atas                                 |
| `## overview`       | Tujuan MVP, daftar fitur, rujukan ke `project.md`               |
| `## states`         | Tabel state dan tombol                                          |
| `## flow`           | Alur penggunaan dari awal sampai selesai                        |
| `## features`       | Satu `###` per fitur, berisi `#### rules` dan `#### acceptance` |
| `## data`           | Tabel database, tipe kolom, koneksi                             |
| `## logging`        | Lokasi, rotasi, level, daftar kejadian                          |
| `## open questions` | Poin `[asumsi]` yang belum dikonfirmasi, atau `belum ada`       |

### Aturan

- Nama fitur sama persis dengan nama fitur di `project.md`.
- Satu aturan ditulis di satu tempat, bagian lain cukup merujuk.
- Riwayat dan alasan tidak ditulis, keduanya berada di `project.md`.
- Status fitur tidak ditulis, status hanya berada di `project.md`.
- Setiap fitur wajib punya kriteria penerimaan berupa checklist.
- Setiap kriteria penerimaan harus bisa diuji.
- Tabel dan paragraf pendek boleh dipakai.
- Nama header baku memakai bahasa Inggris, isi memakai bahasa Indonesia.
- Revisi mengubah isi `mvpXX.md` secara langsung.
- Setelah MVP ditutup, `mvpXX.md` dibekukan dan perubahan masuk ke MVP berikutnya.

## 12. Standar `mvpXX-step.md`

`mvpXX-step.md` menjelaskan **urutan pengerjaan** satu MVP secara rinci.

### Format

markdown

```markdown
# [Proyek] MVP XX Step

## phase 1: [nama phase]

- [ ] S01 [judul step]
  - fitur: [nama fitur di `project.md`, atau `fondasi`]
  - butuh: [nomor step, atau `-`]
  - kerjakan: [tindakan rinci dan rujukan ke bagian `mvpXX.md`]
  - selesai jika: [hasil yang bisa diuji]
```

### Aturan

- Step dikerjakan berurutan sesuai nomor.
- Nomor step unik dan berlanjut antar phase.
- Step tidak dimulai sebelum semua step di `butuh` selesai.
- Satu step menghasilkan satu hal yang bisa dicoba, kira-kira satu commit.
- Step fondasi dikerjakan paling awal.
- Step merujuk aturan di `mvpXX.md` tanpa menyalin aturan.
- Step ditandai `[x]` hanya jika syarat `selesai jika` terpenuhi.
- Saat step pertama suatu fitur dimulai, status fitur di `project.md` menjadi `doing`.
- Status `done` tetap ditentukan oleh kriteria penerimaan di `mvpXX.md`.
- Jika step bertentangan dengan `mvpXX.md`, berhenti dan tanyakan kepada pemilik proyek.
