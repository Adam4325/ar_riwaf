# Aplikasi Laporan UPJ (Windows Forms)

Aplikasi desktop untuk laporan infak UPJ: master kelas & COA, pemasukan, pengeluaran, dashboard, dan cetak/export laporan per periode.

## Jalankan

```bash
cd upj
dotnet run --project AlRiwaf.Upj
```

Atau buka `AlRiwaf.Upj.sln` di Visual Studio.

## Login default

| Field | Nilai |
|-------|--------|
| Username | `admin` |
| Password | `Admin@123` |

## Database (SQLite)

Ya, aplikasi memakai **SQLite** (bukan PostgreSQL portal masjid).

**Lokasi file:**

`%AppData%\AlRiwaf.Upj\upj.db`

Contoh path penuh: `C:\Users\<nama>\AppData\Roaming\AlRiwaf.Upj\upj.db`

### Install / pertama kali jalan — otomatis

Tidak perlu setup database manual. Saat aplikasi **pertama kali dijalankan**, `Database.Initialize()` otomatis:

1. Membuat folder `%AppData%\AlRiwaf.Upj\` jika belum ada
2. Membuat file `upj.db` jika belum ada
3. Membuat tabel: `Users`, `Kelas`, `Coa`, `Pemasukan`, `Pengeluaran`
4. Seed data awal:
   - User `admin` / `Admin@123`
   - 4 COA (10% Pengelola, 10% BAZNAS, 50% & 30% Kegiatan Keagamaan)
   - Master kelas `INFAK KELAS VII-1` s/d `VII-11`

Data tetap tersimpan di AppData meski aplikasi di-update, selama folder tersebut tidak dihapus.

## Modul

- **Master Kelas** — CRUD nama kelas infak
- **Master COA** — CRUD akun pengeluaran (% hanya panduan alokasi)
- **Pemasukan** — tanggal, kelas, jumlah
- **Pengeluaran** — tanggal, pilih COA, jumlah (tidak boleh melebihi sisa saldo / total pemasukan)
- **Dashboard** — Saldo On Book, Saldo Periode, detail transaksi per filter tanggal
- **Cetak Laporan** — preview/print, **Export PDF**, **Export XLSX**

## Saldo

- **Saldo On Book** = seluruh pemasukan − seluruh pengeluaran (abaikan filter tanggal)
- **Saldo Periode** = saldo awal sebelum tanggal filter + pemasukan periode − pengeluaran periode
- **Pengeluaran** divalidasi: jumlah tidak boleh melebihi sisa saldo tersedia

## Export laporan

Di menu **Cetak Laporan**:

- **Export PDF** — file `.pdf`
- **Export XLSX** — file `.xlsx` (Excel)

Isi: daftar pengeluaran periode, total, Saldo On Book, dan Saldo Periode.
