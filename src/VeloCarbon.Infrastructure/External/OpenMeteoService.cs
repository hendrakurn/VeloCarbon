using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;

namespace VeloCarbon.Infrastructure.External;

public record CityPreset(string Name, double Latitude, double Longitude);

public record LocalEnvironmentSnapshot(
    bool IsAvailable,
    string City,
    double? TemperatureC,
    int? HumidityPercent,
    string WeatherSummary,
    int? EuropeanAqi,
    string AqiCategory,
    double? Pm25,
    string EcoTip,
    string Source,
    string? Note = null);

/// <summary>Integrasi opsional Open-Meteo (Weather + Air Quality, tanpa API key) dengan fallback aman saat offline (NFR-02).</summary>
public class OpenMeteoService
{
    public static readonly IReadOnlyList<CityPreset> Cities = new[]
    {
        new CityPreset("Yogyakarta", -7.7956, 110.3695),
        new CityPreset("Jakarta", -6.2088, 106.8456),
        new CityPreset("Bandung", -6.9175, 107.6191),
        new CityPreset("Surabaya", -7.2575, 112.7521),
        new CityPreset("Semarang", -6.9667, 110.4167),
        new CityPreset("Denpasar", -8.6705, 115.2126),
        new CityPreset("Medan", 3.5952, 98.6722),
        new CityPreset("Makassar", -5.1477, 119.4327),
    };

    private static readonly HttpClient SharedHttp = new() { Timeout = TimeSpan.FromSeconds(5) };
    private readonly HttpClient _http;

    public OpenMeteoService() : this(SharedHttp) { }
    public OpenMeteoService(HttpClient http) => _http = http;

    public async Task<LocalEnvironmentSnapshot> GetAsync(string? city = null, double? lat = null, double? lon = null, CancellationToken ct = default)
    {
        var preset = Cities.FirstOrDefault(c => c.Name.Equals(city?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? Cities[0];
        var useLat = lat ?? preset.Latitude;
        var useLon = lon ?? preset.Longitude;
        var label = lat.HasValue && lon.HasValue && string.IsNullOrWhiteSpace(city) ? $"{useLat:0.##}, {useLon:0.##}" : (string.IsNullOrWhiteSpace(city) ? preset.Name : preset.Name);

        var latStr = useLat.ToString(CultureInfo.InvariantCulture);
        var lonStr = useLon.ToString(CultureInfo.InvariantCulture);
        var weatherUrl = $"https://api.open-meteo.com/v1/forecast?latitude={latStr}&longitude={lonStr}&current=temperature_2m,relative_humidity_2m,weather_code&timezone=auto";
        var aqiUrl = $"https://air-quality-api.open-meteo.com/v1/air-quality?latitude={latStr}&longitude={lonStr}&current=european_aqi,pm2_5&timezone=auto";

        try
        {
            var weatherTask = _http.GetFromJsonAsync<JsonElement>(weatherUrl, ct);
            var aqiTask = _http.GetFromJsonAsync<JsonElement>(aqiUrl, ct);
            await Task.WhenAll(weatherTask, aqiTask);

            var wCur = weatherTask.Result.GetProperty("current");
            var aCur = aqiTask.Result.GetProperty("current");

            var temp = wCur.TryGetProperty("temperature_2m", out var tEl) && tEl.ValueKind == JsonValueKind.Number ? tEl.GetDouble() : (double?)null;
            var hum = wCur.TryGetProperty("relative_humidity_2m", out var hEl) && hEl.ValueKind == JsonValueKind.Number ? (int)Math.Round(hEl.GetDouble()) : (int?)null;
            var code = wCur.TryGetProperty("weather_code", out var cEl) && cEl.ValueKind == JsonValueKind.Number ? cEl.GetInt32() : -1;
            var aqi = aCur.TryGetProperty("european_aqi", out var aEl) && aEl.ValueKind == JsonValueKind.Number ? (int)Math.Round(aEl.GetDouble()) : (int?)null;
            var pm25 = aCur.TryGetProperty("pm2_5", out var pEl) && pEl.ValueKind == JsonValueKind.Number ? Math.Round(pEl.GetDouble(), 1) : (double?)null;

            var weatherText = DescribeWeatherCode(code);
            var aqiCat = ClassifyEuropeanAqi(aqi);
            var tip = BuildEcoTip(code, temp, aqi);

            return new LocalEnvironmentSnapshot(true, label, temp, hum, weatherText, aqi, aqiCat, pm25, tip,
                "Open-Meteo Weather & Air Quality API (open-meteo.com)");
        }
        catch
        {
            return new LocalEnvironmentSnapshot(false, label, null, null, "Tidak tersedia (offline)", null, "-", null,
                "Mode offline: data cuaca & kualitas udara tidak tersedia. Perhitungan emisi inti VeloCarbon tetap berjalan penuh secara lokal.",
                "Open-Meteo Weather & Air Quality API (open-meteo.com)",
                "Tidak dapat menjangkau Open-Meteo (offline atau timeout).");
        }
    }

    public static string DescribeWeatherCode(int code) => code switch
    {
        0 => "Cerah",
        1 or 2 => "Cerah berawan",
        3 => "Mendung",
        45 or 48 => "Berkabut",
        51 or 53 or 55 => "Gerimis",
        61 or 63 or 65 => "Hujan",
        80 or 81 or 82 => "Hujan lokal",
        95 or 96 or 99 => "Hujan petir",
        _ => "Berawan"
    };

    public static string ClassifyEuropeanAqi(int? aqi) => aqi switch
    {
        null => "-",
        <= 20 => "Sangat Baik",
        <= 40 => "Baik",
        <= 60 => "Sedang",
        <= 80 => "Kurang Baik",
        <= 100 => "Buruk",
        _ => "Sangat Buruk"
    };

    public static string BuildEcoTip(int weatherCode, double? tempC, int? aqi)
    {
        if (weatherCode is >= 61 and <= 99)
            return "Sedang hujan. Pertimbangkan naik bus atau kereta agar emisi perjalanan tetap rendah.";
        if (aqi is > 60)
            return "Kualitas udara sedang kurang baik. Kurangi pemakaian kendaraan bermotor bila memungkinkan.";
        if (tempC is >= 31)
            return "Suhu cukup panas. Atur AC di 25 sampai 26°C atau gunakan kipas angin supaya konsumsi kWh lebih hemat.";
        return "Cuaca dan udara mendukung. Perjalanan jarak dekat cocok ditempuh dengan jalan kaki atau bersepeda (0 kgCO2e).";
    }
}
