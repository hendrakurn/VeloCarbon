# Instalasi & Konfigurasi VeloCarbon (MVP)

Target: **Windows 10/11 64-bit**. Aplikasi sudah *self-contained* — **tidak perlu memasang .NET**. Yang dibutuhkan hanya basis data PostgreSQL.

## Isi paket

```
VeloCarbon-MVP/
├─ App/VeloCarbon.exe            aplikasi desktop (WPF)
├─ Api/VeloCarbon.Api.exe        layanan Web API (opsional, nilai tambah)
├─ Database/                     docker-compose.yml + setup-database.sql
├─ Dokumen/                      panduan pengguna, API, dan hasil pengujian
├─ Siapkan-Database.bat          menyiapkan PostgreSQL (Docker atau PostgreSQL terpasang)
├─ Jalankan-VeloCarbon.bat       membuka aplikasi
├─ Jalankan-API.bat              menjalankan API + Swagger
└─ BUILD-INFO.txt                versi, commit, tanggal build, dan konfigurasi port
```

## Langkah cepat

Unduh paket dari **[GitHub Release v1.0.0](https://github.com/hendrakurn/VeloCarbon/releases/tag/v1.0.0)**:

- **Opsi A — Paket Cloud (`VeloCarbon-MVP-Cloud.zip`, tanpa install PostgreSQL/Docker):**
  1. **Ekstrak** `VeloCarbon-MVP-Cloud.zip` ke folder mana saja.
  2. Langsung klik dua kali **`Jalankan-VeloCarbon.bat`** *(sudah terhubung ke PostgreSQL Cloud Neon)*.
  3. *(Opsional)* Klik dua kali **`Jalankan-API.bat`** untuk membuka Swagger UI lokal di `http://localhost:5080/swagger`.

- **Opsi B — Paket Lokal / Offline (`VeloCarbon-MVP.zip`):**
  1. **Ekstrak** `VeloCarbon-MVP.zip` ke folder mana saja.
  2. **Siapkan database** — klik dua kali `Siapkan-Database.bat`. Skrip memilih otomatis:
     - jika **Docker Desktop** ada → menjalankan PostgreSQL 16 di container, atau
     - jika **PostgreSQL** sudah terpasang → membuat role & database `velocarbon` (minta password user `postgres`).
  3. **Jalankan** `Jalankan-VeloCarbon.bat`.

Saat pertama dijalankan aplikasi **membuat tabel sendiri (migrasi), mengisi faktor emisi, dan memuat data contoh** (profil "Mahasiswa Demo"). Tidak ada skrip SQL skema yang perlu dijalankan manual.

## Opsi database

| Cara | Perintah / langkah |
| --- | --- |
| Docker | `docker compose -f Database/docker-compose.yml up -d` |
| PostgreSQL terpasang | `psql -U postgres -f Database/setup-database.sql` |
| Manual (pgAdmin) | buat role `velocarbon` / password `velocarbon` dan database `velocarbon` (owner `velocarbon`) |

## Konfigurasi

Pengaturan ada di `App/appsettings.json` (dan `Api/appsettings.json`):

```json
{
  "ConnectionStrings": {
    "VeloCarbon": "Host=localhost;Port=5432;Database=velocarbon;Username=velocarbon;Password=velocarbon"
  },
  "Seed": { "DemoData": true }
}
```

- Ubah `Host`/`Port`/`Username`/`Password` bila PostgreSQL Anda berbeda.
- `Seed:DemoData` — `true` memuat data contoh pada database kosong (tidak menimpa bila profil sudah ada); set `false` untuk database bersih.
- **Konfigurasi lokal di luar Git:** buat file `appsettings.local.json` di samping `VeloCarbon.exe` / `VeloCarbon.Api.exe` (hanya berisi bagian yang ingin diganti; sudah diabaikan di `.gitignore`), atau gunakan environment variable seperti `ConnectionStrings__VeloCarbon` dan `Api__ApiKey`. Jangan pernah menyimpan password produksi atau API key di dalam Git.
- API: `Urls` (default `http://localhost:5080`) dan `Api:ApiKey` (jika diisi, semua endpoint `/api/*` kecuali `/api/health` wajib header `X-Api-Key`).

## Backup & Restore PostgreSQL

| Lingkungan | Backup (`pg_dump`) | Restore (`psql`) |
| --- | --- | --- |
| **PostgreSQL lokal** | `pg_dump -U velocarbon -h localhost -p 5432 -d velocarbon -f backup-velocarbon.sql` | `psql -U velocarbon -h localhost -p 5432 -d velocarbon -f backup-velocarbon.sql` |
| **Docker (`velocarbon-db`)** | `docker exec -t velocarbon-db pg_dump -U velocarbon velocarbon > backup-velocarbon.sql` | `Get-Content backup-velocarbon.sql \| docker exec -i velocarbon-db psql -U velocarbon -d velocarbon` |

*(Jika `pg_dump` / `psql` belum ada di `PATH` Windows, gunakan path lengkap misalnya `"C:\Program Files\PostgreSQL\18\bin\pg_dump.exe"`.)*

## Pemecahan masalah

| Gejala | Penyebab & solusi |
| --- | --- |
| Pesan "tidak dapat terhubung ke basis data" saat membuka aplikasi | PostgreSQL belum berjalan, atau connection string salah. Jalankan `Siapkan-Database.bat` / periksa `appsettings.json`. |
| `password authentication failed` | Username/password di `appsettings.json` tidak sama dengan yang dibuat di PostgreSQL. |
| `database "velocarbon" does not exist` | Jalankan `Siapkan-Database.bat` (atau `Database/setup-database.sql`). |
| Port 5432 sudah dipakai | Hentikan PostgreSQL lain, atau ubah port di `docker-compose.yml` **dan** `Port=` di connection string. |
| Windows SmartScreen memperingatkan | Aplikasi tidak bertanda tangan digital. Pilih *More info → Run anyway*. |
| Port 5080 dipakai (API) | Ubah `Urls` di `Api/appsettings.json`. |

## Untuk pengembang (build dari kode sumber)

Prasyarat: .NET SDK 8, PostgreSQL (atau Docker).

```powershell
docker compose -f deploy/docker-compose.yml up -d                                                     # database
dotnet test VeloCarbon.sln                                                                            # 59 unit test
$env:VELOCARBON_TEST_DB="Host=localhost;Port=5432;Username=postgres;Password=postgres;Database=postgres"; dotnet test VeloCarbon.sln  # 69 test (59 unit + 7 DB + 3 HTTP)
dotnet run --project src/VeloCarbon.Api                                                               # API (Swagger: http://localhost:5080/swagger)
dotnet run --project src/VeloCarbon.App                                                               # WPF (khusus Windows)
.\deploy\build-release.ps1                                                                            # paket dist\VeloCarbon-MVP.zip + .sha256 (PowerShell Windows)
./deploy/build-release.sh                                                                             # paket dist/VeloCarbon-MVP.zip (Git Bash / Linux)
```

Migrasi baru: `dotnet ef migrations add <Nama> -p src/VeloCarbon.Infrastructure -o Persistence/Migrations`.
