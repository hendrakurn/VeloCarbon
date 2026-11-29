# Bukti Pengemasan & Verifikasi Paket Rilis Windows x64 (Issue #17)

| Informasi | Nilai |
| --- | --- |
| **Tautan GitHub Release** | https://github.com/hendrakurn/VeloCarbon/releases/tag/v1.0.0 |
| **Arsip Rilis** | `VeloCarbon-MVP.zip` (PostgreSQL lokal/offline) & `VeloCarbon-MVP-Cloud.zip` (PostgreSQL Cloud Neon, siap langsung pakai) — *self-contained* Windows x64, dibangun dari commit `f8b1409` |
| **Checksum SHA256** | `4ECC8C99315F70AC28213C01A9AD1203DFE4267847ADA79B78BEC74BA8260AFF` (`VeloCarbon-MVP.zip.sha256`) |
| **Skrip Build** | `.\deploy\build-release.ps1` |
| **Tanggal Uji** | 29 November 2026 |
| **Prasyarat Pengguna** | Windows 10/11 64-bit *(tanpa .NET)*. Paket Cloud hanya butuh internet; paket Lokal butuh PostgreSQL lokal **atau** Docker Desktop |
| **Port Default** | PostgreSQL lokal `localhost:5432` (atau Cloud Neon), Web API & Swagger lokal `http://localhost:5080/swagger` |
| **Lokasi Data** | PostgreSQL (`velocarbon` lokal atau Docker volume `velocarbon-data`); override lokal opsional di `App\appsettings.local.json` / `Api\appsettings.local.json` |

## Isi Arsip Terverifikasi

- `App\VeloCarbon.exe` + `App\appsettings.json`
- `Api\VeloCarbon.Api.exe` + `Api\appsettings.json` + `Api\wwwroot\favicon.ico`
- `Database\docker-compose.yml` + `Database\setup-database.sql`
- `Dokumen\API.md`, `INSTALASI.md`, `KEPUTUSAN-BASELINE.md`, `PANDUAN-PENGGUNA.md`, `PENGUJIAN-BlackBox.md`, `PENGUJIAN-BlackBox.docx`
- `Siapkan-Database.bat`, `Jalankan-VeloCarbon.bat`, `Jalankan-API.bat`, `INSTALASI.md`, `BUILD-INFO.txt`

## Hasil Uji Ekstraksi di Folder Bersih (`%TEMP%\vc-clean-test`)

1. **Ekstraksi & struktur arsip:** seluruh 18 berkas & folder terekstrak utuh tanpa error, termasuk `BUILD-INFO.txt`.
2. **Startup Web API (`Api\VeloCarbon.Api.exe`):**
   - `GET http://localhost:5080/api/health` → `200 OK` (`{"status":"ok",...}`)
   - `GET http://localhost:5080/swagger/index.html` → `HTTP 200`
   - `POST http://localhost:5080/api/estimate` (`Distance`, `Car`, `10 km × 2`) → `200 OK`, `kgCO2e: 3.84`, `factorVersion: "2024.1"`
   - `GET http://localhost:5080/api/environment?city=Yogyakarta` → `200 OK`, live Open-Meteo (`29.1°C`, `Cerah berawan`, `AQI 42`, `PM2.5 18.5`)
3. **Startup Desktop (`App\VeloCarbon.exe`) & Error Handling:**
   - Saat PostgreSQL mati → dialog *"VeloCarbon tidak dapat terhubung ke basis data PostgreSQL... Detail: Failed to connect to 127.0.0.1:5432"* (tanpa crash).
   - Saat PostgreSQL aktif → Dashboard terbuka dengan data demo `Mahasiswa Demo` (`47,08 kgCO2e`), data bertahan saat aplikasi dibuka ulang, dan seluruh **69/69 test otomatis** (unit + PostgreSQL + HTTP) lulus.
