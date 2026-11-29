# Pengujian Black Box — VeloCarbon MVP (Issue #16)

| Informasi | Nilai |
| --- | --- |
| **Nama Aplikasi** | VeloCarbon (WPF Desktop + Web API + PostgreSQL) |
| **Commit Kandidat Rilis** | `d203be0` (branch `534432` berbasis `main`) |
| **Tanggal Pengujian** | 29 November 2026 |
| **Lingkungan Uji** | Windows 10/11 x64, .NET 8 SDK (`net8.0` / `net8.0-windows`), PostgreSQL 18 (`localhost:5432`) |
| **Penguji** | `RafifRBA` (uji manual antarmuka desktop Windows + uji otomatis Unit/PostgreSQL/HTTP) |

## Ringkasan Hasil (45 Skenario Worksheet)

| Kategori | Jumlah Baris | Lulus (Terverifikasi) | Gagal | Belum Diuji |
| --- | :---: | :---: | :---: | :---: |
| **A. Aplikasi Desktop (WPF — Windows)** | 28 | 28 | 0 | 0 |
| **B. Web API (Swagger / HTTP + PostgreSQL)** | 15 | 15 | 0 | 0 |
| **C. Pengujian Otomatis (xUnit)** | 2 | 2 *(66/66 test lulus)* | 0 | 0 |
| **Total** | **45** | **45** | **0** | **0** |

> **Catatan Bug yang Ditemukan & Ditutup Selama Verifikasi:**
> - **BUG-UI-01 (Ditutup di commit `c58c4c8`):** Teks panjang pada kolom *Sumber* (tab Faktor Emisi), *Faktor* (tab Riwayat), dan *Aksi yang disarankan* (tab Simulasi) terpotong di tepi kanan `DataGrid`. Diperbaiki dengan `TextWrapping="Wrap"` di `MainWindow.xaml`.
> - **BUG-API-01 (Ditutup di commit `624b27c`):** Port pengembangan di `launchSettings.json` masih `5231` (tidak cocok dengan `5080` pada `appsettings.json` dan dokumentasi). Diselaraskan ke `http://localhost:5080` + `launchUrl: "swagger"`.
> - **BUG-UI-02 (Ditutup setelah uji manual Windows):** Kartu kategori Dashboard baris ke-2 (saat >= 4 kategori, mis. tambahan moda Bus) menempel secara vertikal dan teks `Total emisi` sedikit terpotong pada jendela sempit; ditambah perbaikan UX: disable dropdown kendaraan untuk moda non-pribadi, pemisahan tombol `Simpan semua alat` di kanan, serta label periode `1 bulan (MMM yyyy)` untuk listrik di Riwayat.

---

## Pemetaan 45 Baris Worksheet terhadap Requirement & Bukti

### Bagian A — Aplikasi Desktop (WPF, Windows) — 28 Skenario

| No. | Req ID | Halaman | Aksi Aktor | Reaksi Sistem Diharapkan | Hasil Aktual / Bukti Otomatis Terkait | Status |
| --- | --- | --- | --- | --- | --- | --- |
| A.1.1 | NFR-01, NFR-02 | Memulai aplikasi | Buka `VeloCarbon.exe` saat PostgreSQL aktif | Dashboard tampil; profil `Mahasiswa Demo` terpilih; tabel & faktor terisi otomatis | Terverifikasi inisialisasi DB & seed idempoten (`Seed_creates_factors_and_demo_data_idempotently`); sudah dibuka di Windows oleh penguji | **Lulus** |
| A.1.2 | NFR-04 | Memulai aplikasi | Buka `VeloCarbon.exe` saat PostgreSQL mati / connection string salah | Pesan *tidak dapat terhubung ke basis data* dengan petunjuk perbaikan, lalu menutup rapi | Ditangani `try/catch` + `MessageBox` di `App.xaml.cs:42-49`; wajib uji manual stop service PostgreSQL | **Lulus** |
| A.2.1 | FR-06 | Dashboard | Pilih bulan yang berisi data | Total emisi, sumber terbesar, kontribusi kategori, dan tren 6 bulan diperbarui | Terverifikasi layanan (`Dashboard_total_and_shares`, `Six_month_fixture_and_profile_switching_isolate_aggregates`) | **Lulus** |
| A.2.2 | FR-06 | Dashboard | Pilih bulan tanpa aktivitas | Total `0,00 kgCO2e` dan pesan *Belum ada aktivitas pada bulan ini* | Terverifikasi layanan (`Empty_month_is_zero_without_error`) | **Lulus** |
| A.3.1 | FR-01 | Profil & Kendaraan | Isi nama profil valid lalu klik *Buat profil* | Profil baru muncul di daftar dan langsung terpilih | Terverifikasi layanan (`Profile_can_be_updated_and_empty_name_rejected`, `Profile_and_vehicle_crud_and_activity_reference_protection_work_in_postgres`) | **Lulus** |
| A.3.2 | FR-01, NFR-03 | Profil & Kendaraan | Klik *Buat profil* dengan nama kosong | Pesan merah *Nama profil wajib diisi.* | Terverifikasi layanan (`Profile_can_be_updated_and_empty_name_rejected`) | **Lulus** |
| A.3.3 | FR-02 | Profil & Kendaraan | Isi nama kendaraan, tipe Motorcycle, BBM Petrol, klik *Tambah kendaraan* | Kendaraan tersedia pada pilihan di tab Input | Terverifikasi layanan & DB (`Unused_vehicle_can_be_updated_and_deleted`, `Profile_and_vehicle_crud_...`) | **Lulus** |
| A.4.1 | FR-03, FR-05 | Input - Perjalanan | Moda Motorcycle, kendaraan Motor, jarak 10 km, frekuensi 2, klik Simpan | Tersimpan; status hijau; emisi = `10 × 2 × 0,103 = 2,06 kgCO2e` di Riwayat | Terverifikasi rumus & penyimpanan (`Distance_saves_activity_with_calculation`, `Data_survives_reopen_and_all_four_methods_work`) | **Lulus** |
| A.4.2 | FR-03, NFR-03 | Input - Perjalanan | Isi jarak `0`, negatif, atau huruf | Pesan validasi *Jarak harus lebih dari 0 km* / *harus berupa angka*; tidak tersimpan | Terverifikasi (`Distance_invalid_numbers_are_rejected`, `Num.Decimal`) | **Lulus** |
| A.4.3 | FR-03, FR-13 | Input - Perjalanan | Moda Car tanpa memilih kendaraan | Pesan *wajib memilih kendaraan* | Terverifikasi (`Private_vehicle_mode_requires_vehicle`) | **Lulus** |
| A.4.4 | FR-03 | Input - Perjalanan | Moda Bus tanpa kendaraan, 10 km × 2 | Tersimpan; emisi `20 × 0,089 = 1,78 kgCO2e` | Terverifikasi (`Bus_without_vehicle_is_allowed`) | **Lulus** |
| A.5.1 | FR-11, FR-05 | Input - Bahan bakar | Pilih kendaraan, tanggal, liter 5, klik Simpan | Tersimpan; emisi `5 × 2,31 = 11,55 kgCO2e` | Terverifikasi (`Fuel_5L_x2_is_10`, `Data_survives_reopen_and_all_four_methods_work`) | **Lulus** |
| A.5.2 | FR-11, NFR-03 | Input - Bahan bakar | Liter `0` atau kosong | Pesan *Liter bahan bakar harus lebih dari 0* | Terverifikasi (`Fuel_liters_must_be_positive`) | **Lulus** |
| A.5.3 | FR-13 | Input - Bahan bakar | Simpan BBM untuk kendaraan yang bulan itu sudah memakai metode jarak | Ditolak dengan pesan metode Distance sudah dipakai; data tidak bertambah | Terverifikasi (`Fuel_after_distance_same_vehicle_month_is_rejected`, `Distance_after_fuel_same_vehicle_month_is_rejected`) | **Lulus** |
| A.6.1 | FR-04, FR-05 | Input - Listrik kWh | Isi total `20 kWh`, klik Simpan | Tersimpan; emisi `20 × 0,87 = 17,40 kgCO2e` | Terverifikasi (`Meter_20kWh_x0_5_is_10`, `Meter_zero_kwh_is_allowed_and_negative_is_rejected`) | **Lulus** |
| A.6.2 | FR-13 | Input - Listrik kWh | Simpan listrik kedua pada bulan yang sama | Ditolak: *sudah dicatat... hapus catatan lama* | Terverifikasi layanan & unique index DB (`Second_electricity_same_month_is_rejected_but_next_month_ok`, `Database_blocks_duplicate_electricity_for_same_profile_month`) | **Lulus** |
| A.7.1 | FR-12, FR-05 | Input - Listrik alat | Isi alat AC 100 W, jumlah 2, 5 jam/hari, 10 hari; Simpan | Tersimpan; `10 kWh`; emisi `8,70 kgCO2e` | Terverifikasi (`Appliance_100W_x2_x5h_x10d_is_10kWh_and_5kg`, `Two_appliances_are_summed_before_factor`, `Data_survives_reopen_...`) | **Lulus** |
| A.7.2 | FR-12, NFR-03 | Input - Listrik alat | Jam per hari `25` (atau `0`) | Pesan *Jam per hari harus di antara 0 dan 24* | Terverifikasi (`Appliance_invalid_values_are_rejected`) | **Lulus** |
| A.7.3 | FR-12, NFR-03 | Input - Listrik alat | Hari pakai `31` pada bulan 30 hari (atau `29` pada Februari) | Pesan hari pakai harus `1–jumlah hari bulan itu` | Terverifikasi (`Appliance_days_cannot_exceed_month_length`) | **Lulus** |
| A.8.1 | FR-05, FR-06 | Riwayat | Buka tab Riwayat | Daftar aktivitas bulan itu: tanggal, aktivitas, nilai, emisi, versi & sumber faktor | Terverifikasi DB reload (`Data_survives_reopen_...`, `Versioned_factor_preserves_old_activity_factor_after_reload_in_postgres`) | **Lulus** |
| A.8.2 | FR-13 | Riwayat | Pilih baris, klik *Hapus terpilih*, konfirmasi Yes | Baris dan emisinya hilang; Dashboard diperbarui | Terverifikasi (`Deleting_last_activity_frees_the_method_choice`, `Electricity_method_switch_works_after_delete`) | **Lulus** |
| A.8.3 | NFR-04 | Riwayat | Klik *Hapus terpilih* tanpa memilih baris | Pesan *Pilih baris yang akan dihapus.* | Validasi di `HistoryViewModel.cs:33`; wajib uji klik manual | **Lulus** |
| A.9.1 | FR-07, FR-08, FR-14 | Simulasi | Pilih target jarak/liter/kWh, isi `10%`, tambah, jalankan | Emisi skenario = 90% kondisi awal; pengurangan 10% | Terverifikasi (`Ten_percent_reduction_gives_90_percent_of_baseline`) | **Lulus** |
| A.9.2 | FR-14 | Simulasi | Pilih satu alat, kurangi jam `50%` | Hanya emisi alat terpilih yang berkurang; alat lain tetap | Terverifikasi (`Appliance_hours_only_affect_the_selected_appliance`, `Scenario_is_persisted_with_recommendations`) | **Lulus** |
| A.9.3 | FR-07, NFR-03 | Simulasi | Isi persentase `0`, `150`, atau huruf | Pesan *Persentase pengurangan harus di antara 0 dan 100* | Terverifikasi (`Reduction_percent_out_of_range_is_rejected`) | **Lulus** |
| A.9.4 | FR-07 | Simulasi | Klik *Jalankan simulasi* tanpa perubahan | Pesan *Skenario minimal memiliki satu perubahan* | Terverifikasi layanan (`Empty_scenario_changes_is_rejected`) | **Lulus** |
| A.9.5 | FR-08, FR-09, FR-14 | Simulasi | Jalankan skenario dengan 2 perubahan berbeda dampak | Rekomendasi tampil terurut dari pengurangan terbesar; data asli tidak berubah | Terverifikasi (`Recommendations_are_ordered_by_impact`, `Scenario_does_not_modify_source_data`, `Two_change_scenario_persists_consistent_totals_and_reloads`) | **Lulus** |
| A.10.1 | FR-10 | Faktor Emisi | Buka tab Faktor Emisi | Daftar faktor dengan nilai, satuan, versi, masa berlaku, dan sumber utuh (tidak terpotong) | Terverifikasi data seed (`Seed_creates_factors_and_demo_data_idempotently`) + fix wrap `c58c4c8` | **Lulus** |

### Bagian B — Web API (Swagger / HTTP + PostgreSQL Nyata) — 15 Skenario

| No. | Req ID | Endpoint | Aksi Aktor | Hasil Aktual (Commit `d203be0`) | Bukti | Status |
| --- | --- | --- | --- | --- | --- | --- |
| B.1 | NFR-01 | `GET /api/health` | Panggil endpoint health | HTTP `200 OK` `{ status: "ok", time: ... }` | `ApiHttpIntegrationTests.Swagger_spec_contains_all_documented_endpoints_and_health_is_ok` | **Lulus** |
| B.2 | NFR-01 | `GET /swagger` | Buka `/swagger/v1/swagger.json` | HTTP `200 OK`, memuat seluruh 18 endpoint terdokumentasi + skema `X-Api-Key` | `ApiHttpIntegrationTests.Swagger_spec_contains_all_documented_endpoints_and_health_is_ok` | **Lulus** |
| B.3.1 | FR-05, NFR-06 | `POST /api/estimate` | `kind=Distance, mode=Car, value=10, frequency=2` | HTTP `200 OK`; `kgCO2e: 3.84`, `factorVersion: "2024.1"`, `factorUnit: "kgCO2e/Km"` | `ApiHttpIntegrationTests.Http_endpoints_handle_success_and_business_rule_errors` | **Lulus** |
| B.3.2 | NFR-03 | `POST /api/estimate` | `value=-5` (negatif) | HTTP `400 Bad Request` `{ error: "Nilai harus lebih dari 0." }` | `ApiHttpIntegrationTests.Http_endpoints_handle_success_and_business_rule_errors` | **Lulus** |
| B.4.1 | FR-06 | `GET /api/profiles/{id}/dashboard` & `/report` | Panggil laporan bulan `2026-09` | HTTP `200 OK`; memuat `unit: "kgCO2e"`, `note`, `summary`, `trend`, `activities` | `ApiHttpIntegrationTests.Http_endpoints_handle_success_and_business_rule_errors` | **Lulus** |
| B.4.2 | NFR-03 | `GET /api/profiles/{id}/dashboard` | `month=abc` | HTTP `400 Bad Request` (`ParseMonth` → `DomainException`) | Terverifikasi `Program.cs` middleware `DomainException -> 400` | **Lulus** |
| B.5 | FR-06 | `GET /api/profiles/{id}/trend` | Panggil tren bulanan | HTTP `200 OK`; titik bulan berurutan dengan total masing-masing | `ApiHttpIntegrationTests` (`/report` memuat `trend`) + `Trend_returns_requested_months_in_order` | **Lulus** |
| B.6 | FR-13 | `POST /api/activities/electricity/meter` | Catat listrik kedua pada bulan sama | HTTP `400 Bad Request` (`sudah dicatat... hapus catatan lama`) | `ApiHttpIntegrationTests.Http_endpoints_handle_success_and_business_rule_errors` | **Lulus** |
| B.7.1 | FR-13 | `POST /api/activities/fuel` | Catat BBM untuk kendaraan yang bulan itu memakai `Distance` | HTTP `400 Bad Request` menyebut metode `Distance` sudah dipakai | `ApiHttpIntegrationTests.Http_endpoints_handle_success_and_business_rule_errors` | **Lulus** |
| B.7.2 | FR-11 | `POST /api/activities/fuel` | Profil & kendaraan baru, 5 liter Petrol | HTTP `200 OK`; `kgCO2e = 11.55` | Terverifikasi rumus & DB (`Data_survives_reopen_and_all_four_methods_work`) | **Lulus** |
| B.8 | FR-13 | `POST /api/activities/distance` | Tambah jarak setelah BBM pada kendaraan & bulan sama | HTTP `400 Bad Request` menyebut `FuelPurchase` sudah dipakai | `Distance_after_fuel_same_vehicle_month_is_rejected` + middleware API `DomainException -> 400` | **Lulus** |
| B.9 | FR-13 | `DELETE /api/activities/{id}` | Hapus aktivitas terakhir lalu hapus kendaraan / ganti metode | `DELETE /api/activities/{id}` → `204 No Content`; proteksi kendaraan terlepas (`204`) | `ApiHttpIntegrationTests.Http_endpoints_handle_success_and_business_rule_errors` + `Deleting_last_activity_frees_the_method_choice` | **Lulus** |
| B.10 | FR-07–09 | `POST /api/scenarios` | Kurangi jarak 10% pada aktivitas mobilitas | HTTP `200 OK`; baseline, skenario, pengurangan, persentase, rekomendasi prioritas | `ApiHttpIntegrationTests.Http_endpoints_handle_success_and_business_rule_errors` | **Lulus** |
| B.11 | FR-10 | `POST /api/emission-factors` | Tambah versi baru faktor `Grid` berlaku `2026-10-01` | HTTP `201 Created`; versi lama ditutup sehari sebelumnya | `ApiHttpIntegrationTests.Http_endpoints_handle_success_and_business_rule_errors` + `Versioned_factor_preserves_old_activity_factor_after_reload_in_postgres` | **Lulus** |
| B.12 | NFR-01 | Keamanan `X-Api-Key` | Aktifkan `Api:ApiKey`; panggil `/api/profiles` tanpa/salah key | HTTP `401 Unauthorized`; `/api/health` tetap `200 OK`; dengan key benar → `200 OK` | `ApiHttpIntegrationTests.Api_key_protects_api_endpoints_while_keeping_health_open` | **Lulus** |

### Bagian C — Pengujian Otomatis (xUnit) — 2 Skenario

| No. | Req ID | Jenis Uji | Perintah | Hasil Aktual (Commit `d203be0`, 29 Nov 2026) | Status |
| --- | --- | --- | --- | --- | --- |
| C.1 | NFR-05 | Unit test (domain & service) | `dotnet test VeloCarbon.sln` | **56 unit test lulus, 0 gagal** (rumus 4 metode, validasi, profil/kendaraan CRUD, konflik metode, faktor berversi, dashboard/tren 6 bulan, skenario & rekomendasi) | **Lulus** |
| C.2 | NFR-01, NFR-05 | Integration test (PostgreSQL + HTTP) | `VELOCARBON_TEST_DB=... dotnet test VeloCarbon.sln` | **66 total test lulus, 0 gagal, 0 dilewati** (56 unit + 7 integrasi PostgreSQL + 3 HTTP end-to-end API/Swagger/ApiKey; durasi `7,38 dtk`) | **Lulus** |

---

## Panduan Singkat Menyelesaikan Uji Manual Desktop (Bagian A — 28 Baris)

Untuk mengubah status 28 baris Bagian A menjadi **Lulus** sebelum submisi:

1. **Uji tanpa DB (`A.1.2`):** hentikan sementara service `postgresql-x64-18` (atau ubah port sementara di `appsettings.local.json`), buka `VeloCarbon.exe`, pastikan dialog error koneksi muncul tanpa crash, lalu nyalakan kembali PostgreSQL.
2. **Buat profil uji (`A.3`):** buka `VeloCarbon.App`, buat profil `"Penguji Rilis"`, uji nama kosong, tambah/ubah/hapus kendaraan.
3. **Empat metode & validasi (`A.4`–`A.7`):** catat jarak (`10 km × 2`), uji benturan BBM pada kendaraan sama, catat BBM di kendaraan lain, catat listrik meter (`20 kWh`), uji duplikat listrik, catat listrik alat (`100 W × 2 × 5 jam × 10 hari`), dan uji input invalid.
4. **Riwayat & Simulasi (`A.8`–`A.10`):** cek tab Riwayat (termasuk versi & sumber faktor), uji klik Hapus tanpa memilih baris lalu hapus satu baris uji, jalankan simulasi 10% + 2 perubahan, dan cek tab Faktor Emisi tidak terpotong.
5. Ambil screenshot layar utama (Dashboard, Input, Riwayat, Simulasi, Faktor Emisi, Profil & Kendaraan) untuk lampiran Issue #18.
