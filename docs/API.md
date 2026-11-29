# VeloCarbon Web API

- **Demo Online (Railway + Neon):** https://velocarbon-production.up.railway.app/swagger
- **Lokal default:** `http://localhost:5080` — dokumentasi interaktif (Swagger UI): `/swagger` (dokumen OpenAPI: `/swagger/v1/swagger.json`).
Format JSON, enum berupa teks.

## Status HTTP & Keamanan

| Kode | Arti | Format Respons |
| --- | --- | --- |
| `200 OK` | Permintaan berhasil | Objek/array JSON |
| `201 Created` | Data baru berhasil dibuat (`POST /api/profiles`, `/vehicles`, `/emission-factors`) | Objek JSON + header `Location` |
| `204 No Content` | Penghapusan berhasil (`DELETE /api/activities/{id}`, `/vehicles/{vehicleId}`) | Kosong |
| `400 Bad Request` | Pelanggaran aturan bisnis / validasi input (`DomainException`) | `{ "error": "pesan yang dapat ditindaklanjuti" }` |
| `401 Unauthorized` | Header `X-Api-Key` kosong/salah saat `Api:ApiKey` aktif | `{ "error": "X-Api-Key tidak valid." }` |
| `404 Not Found` | Profil tidak ditemukan (`GET /api/profiles/{id}`) | `{ "error": "Profil tidak ditemukan." }` |

Jika `Api:ApiKey` diisi di `appsettings.local.json` atau environment variable `Api__ApiKey`, seluruh endpoint `/api/*` (kecuali `/api/health`) wajib menyertakan header `X-Api-Key`. Di Swagger UI, klik tombol **Authorize** untuk mengisi `X-Api-Key`.

## Daftar Endpoint

| Metode | Endpoint | Status Sukses | Fungsi |
| --- | --- | --- | --- |
| `GET` | `/api/health` | `200` | Cek layanan (`status`, `time`) — bebas API key |
| `GET` | `/api/environment?city=Yogyakarta` | `200` | **Integrasi eksternal opsional (Open-Meteo):** cuaca lokal, AQI, PM2.5, dan saran ramah lingkungan (fallback aman saat offline) |
| `POST` | `/api/estimate` | `200` | **Kalkulator cepat** emisi sekali pakai (tidak disimpan); mengembalikan `activityValue`, `unit`, `factor`, `factorUnit`, `factorSource`, `factorVersion`, `kgCO2e`, `note` |
| `GET` | `/api/emission-factors` | `200` | Daftar seluruh faktor emisi (kategori, subkategori, nilai, satuan, sumber, versi, masa berlaku, status aktif) |
| `POST` | `/api/emission-factors` | `201` | Tambah **versi baru** faktor (versi lama ditutup sehari sebelum `validFrom` baru, tidak ditimpa) |
| `GET` | `/api/profiles` | `200` | Daftar seluruh profil beserta kendaraannya |
| `POST` | `/api/profiles` | `201` | Buat profil baru (`{ "name": "..." }`) |
| `GET` | `/api/profiles/{id}` | `200` / `404` | Detail profil + kendaraan |
| `PUT` | `/api/profiles/{id}` | `200` | Ubah nama profil (`{ "name": "..." }`) |
| `POST` | `/api/profiles/{id}/vehicles` | `201` | Tambah kendaraan (`{ "name", "vehicleType", "fuelType" }`) |
| `PUT` | `/api/profiles/{id}/vehicles/{vehicleId}` | `200` | Ubah kendaraan (tipe/BBM ditolak `400` bila sudah dipakai aktivitas) |
| `DELETE` | `/api/profiles/{id}/vehicles/{vehicleId}` | `204` | Hapus kendaraan (ditolak `400` bila masih dipakai aktivitas) |
| `GET` | `/api/profiles/{id}/activities?month=yyyy-MM` | `200` | Aktivitas satu bulan beserta emisi (`kgCO2e`), `factorSource`, dan `factorVersion` |
| `POST` | `/api/activities/distance` | `200` | Catat perjalanan berbasis jarak × frekuensi |
| `POST` | `/api/activities/fuel` | `200` | Catat pembelian bahan bakar (liter) |
| `POST` | `/api/activities/electricity/meter` | `200` | Catat listrik total kWh meter (`0` diperbolehkan untuk bulan tanpa konsumsi) |
| `POST` | `/api/activities/electricity/appliances` | `200` | Catat listrik estimasi alat elektronik |
| `DELETE` | `/api/activities/{id}` | `204` | Hapus aktivitas (membebaskan kunci metode bulanan bila aktivitas terakhir) |
| `GET` | `/api/profiles/{id}/dashboard?month=yyyy-MM` | `200` | Ringkasan bulan: total emisi, kontribusi per kategori, sumber terbesar |
| `GET` | `/api/profiles/{id}/trend?endMonth=yyyy-MM&months=6` | `200` | Tren bulanan (`months` 1–36, default 6) |
| `GET` | `/api/profiles/{id}/report?month=yyyy-MM` | `200` | Laporan gabungan (`unit`, `note`, `summary`, `trend`, `activities`) |
| `POST` | `/api/scenarios` | `200` | Jalankan & simpan skenario pengurangan beserta rekomendasi terurut dampak |
| `GET` | `/api/profiles/{id}/scenarios` | `200` | Daftar skenario tersimpan milik profil |

## Contoh Payload & Permintaan

```bash
# 1. Cek layanan
curl http://localhost:5080/api/health

# 2. Kalkulator cepat: mobil 10 km x 2 perjalanan (dengan X-Api-Key bila diaktifkan)
curl -X POST http://localhost:5080/api/estimate -H "Content-Type: application/json" \
  -d '{"kind":"Distance","value":10,"mode":"Car","frequency":2}'
# -> {"activityValue":20,"unit":"Km","factor":0.192,"factorUnit":"kgCO2e/Km","factorSource":"...","factorVersion":"2024.1","kgCO2e":3.84,"note":"..."}

# 3. Tambah versi baru faktor listrik (versi lama otomatis ditutup sehari sebelumnya)
curl -X POST http://localhost:5080/api/emission-factors -H "Content-Type: application/json" \
  -d '{"category":"Electricity","subcategory":"Grid","value":0.85,"unit":"KWh","source":"KESDM/PLN 2026","version":"2026.1","validFrom":"2026-11-01","isActive":true}'

# 4. Catat listrik 50 kWh (Oktober 2026)
curl -X POST http://localhost:5080/api/activities/electricity/meter -H "Content-Type: application/json" \
  -d '{"profileId":"<id-profil>","month":"2026-10-01","usageKWh":50}'

# 5. Simulasi: kurangi jarak 10%
curl -X POST http://localhost:5080/api/scenarios -H "Content-Type: application/json" \
  -d '{"profileId":"<id>","name":"Hemat 10%","month":"2026-10-01",
       "changes":[{"changeType":"ReduceDistance","targetActivityRecordId":"<id-aktivitas>","reductionPercent":10}]}'
```

- `kind` pada `/api/estimate`: `Distance` (wajib `mode`, opsional `frequency`), `Fuel` (wajib `fuelType`), `Electricity`.
- `changeType` pada `/api/scenarios`: `ReduceDistance`, `ReduceLiters`, `ReduceKWh`, `ReduceApplianceHours` (wajib `targetApplianceUsageId`).
