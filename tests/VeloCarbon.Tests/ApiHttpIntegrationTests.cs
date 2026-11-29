using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using VeloCarbon.Infrastructure.Persistence;

namespace VeloCarbon.Tests;

/// <summary>Tes HTTP end-to-end terhadap VeloCarbon.Api memakai database PostgreSQL terpisah per tes.</summary>
public class ApiHttpIntegrationTests
{
    private sealed class TestApiFactory : WebApplicationFactory<Program>
    {
        public string ConnectionString { get; }
        private readonly string? _apiKey;
        private readonly bool _seedDemo;

        public TestApiFactory(string? apiKey = null, bool seedDemo = false)
        {
            var dbName = "vc_api_" + Guid.NewGuid().ToString("N")[..10];
            var baseCs = Environment.GetEnvironmentVariable("VELOCARBON_TEST_DB")!;
            ConnectionString = new Npgsql.NpgsqlConnectionStringBuilder(baseCs) { Database = dbName }.ToString();
            _apiKey = apiKey;
            _seedDemo = seedDemo;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("ConnectionStrings:VeloCarbon", ConnectionString);
            builder.UseSetting("Seed:DemoData", _seedDemo.ToString());
            builder.UseSetting("Api:ApiKey", _apiKey ?? "");
        }

        public async Task DropDatabaseAsync()
        {
            var opts = new Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<VeloCarbonDbContext>()
                .UseNpgsql(ConnectionString).Options;
            await using var db = new VeloCarbonDbContext(opts);
            await db.Database.EnsureDeletedAsync();
        }
    }

    [FactIfDb]
    public async Task Swagger_spec_contains_all_documented_endpoints_and_health_is_ok()
    {
        await using var factory = new TestApiFactory();
        try
        {
            var client = factory.CreateClient();
            var health = await client.GetAsync("/api/health");
            Assert.Equal(HttpStatusCode.OK, health.StatusCode);

            var swaggerRes = await client.GetAsync("/swagger/v1/swagger.json");
            Assert.Equal(HttpStatusCode.OK, swaggerRes.StatusCode);
            using var doc = JsonDocument.Parse(await swaggerRes.Content.ReadAsStringAsync());
            var paths = doc.RootElement.GetProperty("paths").EnumerateObject().Select(p => p.Name).ToHashSet();

            string[] expectedPaths =
            {
                "/api/health",
                "/api/environment",
                "/api/estimate",
                "/api/emission-factors",
                "/api/profiles",
                "/api/profiles/{id}",
                "/api/profiles/{id}/vehicles",
                "/api/profiles/{id}/vehicles/{vehicleId}",
                "/api/profiles/{id}/activities",
                "/api/activities/distance",
                "/api/activities/fuel",
                "/api/activities/electricity/meter",
                "/api/activities/electricity/appliances",
                "/api/activities/{id}",
                "/api/profiles/{id}/dashboard",
                "/api/profiles/{id}/trend",
                "/api/profiles/{id}/report",
                "/api/scenarios",
                "/api/profiles/{id}/scenarios"
            };
            foreach (var p in expectedPaths)
                Assert.Contains(p, paths);
        }
        finally { await factory.DropDatabaseAsync(); }
    }

    [FactIfDb]
    public async Task Http_endpoints_handle_success_and_business_rule_errors()
    {
        await using var factory = new TestApiFactory();
        try
        {
            var client = factory.CreateClient();

            // 1. Estimate sukses & invalid (400)
            var estOk = await client.PostAsJsonAsync("/api/estimate", new { kind = "Distance", value = 10, mode = "Car", frequency = 2 });
            Assert.Equal(HttpStatusCode.OK, estOk.StatusCode);
            using (var estJson = JsonDocument.Parse(await estOk.Content.ReadAsStringAsync()))
            {
                Assert.Equal(3.84m, estJson.RootElement.GetProperty("kgCO2e").GetDecimal());
                Assert.Equal("2024.1", estJson.RootElement.GetProperty("factorVersion").GetString());
                Assert.Equal("kgCO2e/Km", estJson.RootElement.GetProperty("factorUnit").GetString());
            }

            var estBad = await client.PostAsJsonAsync("/api/estimate", new { kind = "Distance", value = -5, mode = "Car", frequency = 1 });
            Assert.Equal(HttpStatusCode.BadRequest, estBad.StatusCode);
            Assert.Contains("error", await estBad.Content.ReadAsStringAsync());

            // 2. Profil CRUD + 404
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/profiles/{Guid.NewGuid()}")).StatusCode);
            var createProf = await client.PostAsJsonAsync("/api/profiles", new { name = "Penguji HTTP" });
            Assert.Equal(HttpStatusCode.Created, createProf.StatusCode);
            var profileId = JsonDocument.Parse(await createProf.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();

            var updProf = await client.PutAsJsonAsync($"/api/profiles/{profileId}", new { name = "Penguji HTTP Baru" });
            Assert.Equal(HttpStatusCode.OK, updProf.StatusCode);

            // 3. Kendaraan CRUD + proteksi hapus
            var addVeh = await client.PostAsJsonAsync($"/api/profiles/{profileId}/vehicles", new { name = "Motor Uji", vehicleType = "Motorcycle", fuelType = "Petrol" });
            Assert.Equal(HttpStatusCode.Created, addVeh.StatusCode);
            var vehicleId = JsonDocument.Parse(await addVeh.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();

            // 4. Aktivitas + konflik aturan bisnis (400)
            var addDist = await client.PostAsJsonAsync("/api/activities/distance", new { profileId, vehicleId, date = "2026-09-05", mode = "Motorcycle", distanceKm = 10, frequency = 2 });
            Assert.Equal(HttpStatusCode.OK, addDist.StatusCode);
            var distId = JsonDocument.Parse(await addDist.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();

            var fuelConflict = await client.PostAsJsonAsync("/api/activities/fuel", new { profileId, vehicleId, date = "2026-09-08", fuelType = "Petrol", liters = 5 });
            Assert.Equal(HttpStatusCode.BadRequest, fuelConflict.StatusCode);

            var addMeter = await client.PostAsJsonAsync("/api/activities/electricity/meter", new { profileId, month = "2026-09-01", usageKWh = 20 });
            Assert.Equal(HttpStatusCode.OK, addMeter.StatusCode);

            var dupElec = await client.PostAsJsonAsync("/api/activities/electricity/meter", new { profileId, month = "2026-09-10", usageKWh = 30 });
            Assert.Equal(HttpStatusCode.BadRequest, dupElec.StatusCode);

            // 5. Dashboard, trend, report
            var report = await client.GetAsync($"/api/profiles/{profileId}/report?month=2026-09");
            Assert.Equal(HttpStatusCode.OK, report.StatusCode);
            using (var repJson = JsonDocument.Parse(await report.Content.ReadAsStringAsync()))
            {
                Assert.Equal("kgCO2e", repJson.RootElement.GetProperty("unit").GetString());
                Assert.False(string.IsNullOrWhiteSpace(repJson.RootElement.GetProperty("note").GetString()));
            }

            // 6. Skenario
            var runScn = await client.PostAsJsonAsync("/api/scenarios", new
            {
                profileId,
                name = "Hemat 10%",
                month = "2026-09-01",
                changes = new[] { new { changeType = "ReduceDistance", targetActivityRecordId = distId, reductionPercent = 10 } }
            });
            Assert.Equal(HttpStatusCode.OK, runScn.StatusCode);

            // 7. Tambah versi faktor baru (201)
            var addFactor = await client.PostAsJsonAsync("/api/emission-factors", new
            {
                category = "Electricity", subcategory = "Grid", value = 0.85, unit = "KWh",
                source = "KESDM/PLN 2026", version = "2026.1", validFrom = "2026-10-01", isActive = true
            });
            Assert.Equal(HttpStatusCode.Created, addFactor.StatusCode);

            // 8. Hapus aktivitas -> bebas hapus kendaraan (204)
            Assert.Equal(HttpStatusCode.BadRequest, (await client.DeleteAsync($"/api/profiles/{profileId}/vehicles/{vehicleId}")).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/activities/{distId}")).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/profiles/{profileId}/vehicles/{vehicleId}")).StatusCode);
        }
        finally { await factory.DropDatabaseAsync(); }
    }

    [FactIfDb]
    public async Task Api_key_protects_api_endpoints_while_keeping_health_open()
    {
        await using var factory = new TestApiFactory(apiKey: "rahasia-uji-123");
        try
        {
            var client = factory.CreateClient();

            // /api/health tetap terbuka
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/health")).StatusCode);

            // Tanpa header -> 401
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/profiles")).StatusCode);

            // Header salah -> 401
            using var wrongReq = new HttpRequestMessage(HttpMethod.Get, "/api/profiles");
            wrongReq.Headers.Add("X-Api-Key", "salah");
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(wrongReq)).StatusCode);

            // Header benar -> 200
            using var okReq = new HttpRequestMessage(HttpMethod.Get, "/api/profiles");
            okReq.Headers.Add("X-Api-Key", "rahasia-uji-123");
            Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(okReq)).StatusCode);
        }
        finally { await factory.DropDatabaseAsync(); }
    }
}
