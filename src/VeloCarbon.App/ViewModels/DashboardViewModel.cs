using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VeloCarbon.App.Infrastructure;
using VeloCarbon.Core.Services;
using VeloCarbon.Infrastructure.External;

namespace VeloCarbon.App.ViewModels;

public record CategoryRow(string Label, string KgText, string ShareText, double BarWidth);
public record TrendBar(string Month, string KgText, double BarHeight);

public partial class DashboardViewModel : ObservableObject
{
    private readonly ScopeRunner _run; private readonly Shell _shell;
    [ObservableProperty] private string _totalText = "0,00 kgCO2e";
    [ObservableProperty] private string _topSource = "-";
    [ObservableProperty] private bool _isEmpty = true;
    [ObservableProperty] private string _selectedCity = "Yogyakarta";
    [ObservableProperty] private string _envTempText = "-";
    [ObservableProperty] private string _envWeatherDetail = "Memuat data cuaca...";
    [ObservableProperty] private string _envAqiValue = "-";
    [ObservableProperty] private string _envAqiCategory = "Memuat...";
    [ObservableProperty] private string _envPm25Value = "-";
    [ObservableProperty] private string _envTipText = "Data lingkungan diambil dari Open-Meteo dan tetap aman saat offline.";
    private bool _envLoaded;

    public string[] Cities { get; } = OpenMeteoService.Cities.Select(c => c.Name).ToArray();
    public ObservableCollection<CategoryRow> Categories { get; } = new();
    public ObservableCollection<TrendBar> Trend { get; } = new();

    public DashboardViewModel(ScopeRunner run, Shell shell) { _run = run; _shell = shell; }

    partial void OnSelectedCityChanged(string value) => _ = LoadEnvironmentAsync();

    public async Task LoadAsync()
    {
        var id = _shell.RequireProfile();
        var (summary, trend) = await _run.RunAsync(async sp =>
        {
            var d = (DashboardService)sp.GetService(typeof(DashboardService))!;
            return (await d.GetSummaryAsync(id, _shell.SelectedMonth), await d.GetTrendAsync(id, _shell.SelectedMonth, 6));
        });
        TotalText = Num.Kg(summary.TotalKgCO2e);
        TopSource = summary.TopSource ?? "Belum ada data";
        IsEmpty = summary.Categories.Count == 0;
        Categories.Clear();
        foreach (var c in summary.Categories)
            Categories.Add(new CategoryRow(c.Label, Num.Kg(c.KgCO2e), $"{c.SharePercent:0.#}%", (double)c.SharePercent * 3.2));
        Trend.Clear();
        var max = trend.Max(t => t.TotalKgCO2e);
        foreach (var t in trend)
            Trend.Add(new TrendBar(t.Month.ToString("MMM yy"), Num.Kg(t.TotalKgCO2e), max == 0 ? 2 : Math.Max(2, (double)(t.TotalKgCO2e / max) * 140)));

        if (!_envLoaded) { _envLoaded = true; _ = LoadEnvironmentAsync(); }
    }

    [RelayCommand]
    public async Task LoadEnvironmentAsync()
    {
        EnvWeatherDetail = $"Memuat data {SelectedCity}...";
        var snap = await _run.RunAsync(sp => ((OpenMeteoService)sp.GetService(typeof(OpenMeteoService))!).GetAsync(SelectedCity));
        if (snap.IsAvailable)
        {
            EnvTempText = $"{snap.TemperatureC:0.#} °C";
            EnvWeatherDetail = $"{snap.WeatherSummary}, kelembapan {snap.HumidityPercent}%";
            EnvAqiValue = $"AQI {snap.EuropeanAqi}";
            EnvAqiCategory = snap.AqiCategory;
            EnvPm25Value = $"{snap.Pm25:0.#} µg/m³";
            EnvTipText = snap.EcoTip;
        }
        else
        {
            EnvTempText = "Offline";
            EnvWeatherDetail = "Open-Meteo tidak terjangkau";
            EnvAqiValue = "-";
            EnvAqiCategory = "Tidak tersedia";
            EnvPm25Value = "-";
            EnvTipText = snap.EcoTip;
        }
    }
}
