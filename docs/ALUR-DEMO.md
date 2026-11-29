# Alur Demo & Checklist Penyerahan MVP VeloCarbon (Issue #18)

Dokumen ini menjadi panduan eksekusi demo (durasi ±5 menit) sekaligus daftar ringkas seluruh artefak dan bukti yang disiapkan untuk penyerahan MVP VeloCarbon.

## 1. Alur Demo End-to-End (5 Menit)

### Persiapan (sebelum presentasi)
- Gunakan paket rilis dari [GitHub Release v1.0.0](https://github.com/hendrakurn/VeloCarbon/releases/tag/v1.0.0) (`VeloCarbon-MVP-Cloud.zip` yang langsung terhubung ke PostgreSQL Cloud Neon, atau `VeloCarbon-MVP.zip` dengan PostgreSQL lokal di `localhost:5432`).
- Siapkan 2 jendela lokal: aplikasi desktop (`Jalankan-VeloCarbon.bat` atau `dotnet run --project src/VeloCarbon.App`) dan browser di Swagger lokal (`http://localhost:5080/swagger` dari `Jalankan-API.bat` atau `dotnet run --project src/VeloCarbon.Api`).

### Langkah Demo
1. **Buka Aplikasi & Dashboard (1 menit)**
   - Tunjukkan aplikasi desktop WPF terbuka dengan profil **Mahasiswa Demo** (migrasi & seed otomatis tanpa skrip manual).
   - Jelaskan total emisi bulan berjalan (`kgCO2e` = kilogram CO₂ ekuivalen), sumber terbesar, kontribusi kategori, grafik tren 6 bulan, serta kartu **Kondisi lingkungan lokal (Open-Meteo)** (cuaca, AQI, PM2.5, dan saran kontekstual yang tetap aman saat offline).
2. **Profil, Kendaraan, & Empat Metode Input (1,5 menit)**
   - Buka tab **Profil & Kendaraan**: tunjukkan buat/ubah profil serta tambah/ubah/hapus kendaraan (beserta proteksi bila kendaraan sudah punya aktivitas).
   - Buka tab **Input Aktivitas**:
     - Tunjukkan **Jarak perjalanan** (pratinjau emisi live; dropdown kendaraan otomatis nonaktif untuk `Bus`/`Train`/`Walk`/`Bicycle`).
     - Tunjukkan **Pembelian BBM** dan bukti validasi anti-hitung ganda jika kendaraan yang sama sudah memakai metode jarak pada bulan tersebut.
     - Tunjukkan **Meter listrik** (mendukung `0 kWh` untuk bulan tanpa konsumsi) dan **Estimasi alat** (pratinjau kWh per baris & total, serta tombol **Muat alat bulan ini** untuk menambah alat tanpa hitung ganda).
3. **Riwayat & Faktor Emisi Berversi (1 menit)**
   - Buka tab **Riwayat**: tunjukkan periode listrik (`1 bulan (Nov 2026)`), nilai aktivitas, emisi, serta versi + sumber faktor yang dipakai pada setiap catatan.
   - Buka tab **Faktor Emisi**: tunjukkan seluruh 9 faktor lokal beserta sumber referensi (DEFRA/IPCC/KESDM-PLN), satuan, versi (`2024.1`), dan masa berlaku.
4. **Simulasi Skenario & Rekomendasi (1 menit)**
   - Buka tab **Simulasi**: beri nama skenario, tambahkan 2 target pengurangan (mis. motor `50%` + lampu `10%`), klik **Jalankan simulasi**.
   - Tunjukkan perbandingan **Kondisi awal vs Dengan skenario**, **Estimasi pengurangan (`kgCO2e` & `%`)**, **Rekomendasi terurut dari dampak terbesar**, serta pastikan catatan asli di Riwayat tidak berubah.
5. **Web API & Swagger UI (0,5 menit)**
   - Buka `http://localhost:5080/swagger`: jalankan `POST /api/estimate` (kalkulator cepat sekali pakai) dan `GET /api/environment?city=Yogyakarta` (Open-Meteo live), serta tunjukkan tombol **Authorize (`X-Api-Key`)**.

---

## 2. Daftar Artefak & Bukti Penyerahan

| Artefak | Lokasi | Status |
| --- | --- | --- |
| **Source Code & Solution (.NET 8 WPF + API + PostgreSQL)** | `VeloCarbon.sln` (`src/`, `tests/`) | ✅ Build 0 warning / 0 error |
| **Keputusan Baseline & Penyelarasan ERD (11 tabel EF Core vs PR #10)** | [docs/KEPUTUSAN-BASELINE.md](KEPUTUSAN-BASELINE.md) | ✅ Selesai (#11) |
| **PRD Acuan (v0.3 — 4 metode input)** | [docs/PRD-VeloCarbon.md](PRD-VeloCarbon.md) | ✅ Selaras |
| **Panduan Instalasi, Konfigurasi Lokal, & Backup/Restore** | [docs/INSTALASI.md](INSTALASI.md) | ✅ Selesai (#15, #17) |
| **Panduan Pengguna (5 menit + 4 metode + simulasi)** | [docs/PANDUAN-PENGGUNA.md](PANDUAN-PENGGUNA.md) | ✅ Selaras |
| **Dokumentasi Web API (19 endpoint, status HTTP, `X-Api-Key`)** | [docs/API.md](API.md) | ✅ Selesai (#15) |
| **Pengujian Black Box (45/45 Lulus + 69/69 xUnit/DB/HTTP)** | [docs/PENGUJIAN-BlackBox.md](PENGUJIAN-BlackBox.md) & [docs/PENGUJIAN-BlackBox.docx](PENGUJIAN-BlackBox.docx) | ✅ 45/45 Lulus (#16) |
| **Paket Rilis Windows x64 Self-Contained & Bukti Ekstraksi** | [GitHub Release v1.0.0](https://github.com/hendrakurn/VeloCarbon/releases/tag/v1.0.0) + [docs/BUKTI-RILIS-ZIP.md](BUKTI-RILIS-ZIP.md) | ✅ Terverifikasi (#17) |
| **Ringkasan Proyek & Tautan Lengkap** | [README.md](../README.md) | ✅ Selaras |

## 3. Checklist Akhir Sebelum Submisi Tim

- [x] Paket rilis (`VeloCarbon-MVP.zip`, `.sha256`, dan `VeloCarbon-MVP-Cloud.zip`) diunggah ke [GitHub Release v1.0.0](https://github.com/hendrakurn/VeloCarbon/releases/tag/v1.0.0) dan dapat diakses reviewer.
- [ ] Seluruh PR (`534432` → `main`) sudah di-merge dan `main` lulus `dotnet build` & `dotnet test`.
- [ ] Screenshot layar utama (Dashboard, Input Aktivitas, Riwayat, Simulasi, Faktor Emisi, Profil & Kendaraan, Swagger UI lokal) diberi caption pada laporan/worksheet submisi.
- [ ] Seluruh anggota tim (`RafifRBA`, `kuchikamizake05`, `hendrakurn`) menyetujui lingkup dan artefak final.
