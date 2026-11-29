using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VeloCarbon.App.Infrastructure;
using VeloCarbon.Core.Models;
using VeloCarbon.Core.Services;

namespace VeloCarbon.App.ViewModels;

public partial class ApplianceRow : ObservableObject
{
    private readonly Action? _onChanged;
    public ApplianceRow(Action? onChanged = null) => _onChanged = onChanged;

    [ObservableProperty] private string _name = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(EstimatedKWhText))] private string _powerWatt = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(EstimatedKWhText))] private string _quantity = "1";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(EstimatedKWhText))] private string _hoursPerDay = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(EstimatedKWhText))] private string _daysUsed = "";

    partial void OnPowerWattChanged(string value) => _onChanged?.Invoke();
    partial void OnQuantityChanged(string value) => _onChanged?.Invoke();
    partial void OnHoursPerDayChanged(string value) => _onChanged?.Invoke();
    partial void OnDaysUsedChanged(string value) => _onChanged?.Invoke();

    public decimal? EstimatedKWh =>
        Num.TryDecimal(PowerWatt, out var w) && w > 0 &&
        int.TryParse(Quantity, out var q) && q >= 1 &&
        Num.TryDecimal(HoursPerDay, out var h) && h > 0 && h <= 24 &&
        int.TryParse(DaysUsed, out var d) && d >= 1 && d <= 31
            ? w / 1000m * q * h * d
            : null;

    public string EstimatedKWhText => EstimatedKWh is { } kwh ? $"{kwh:0.##} kWh" : "—";
}

public partial class InputViewModel : ObservableObject
{
    private readonly ScopeRunner _run; private readonly Shell _shell; private readonly Func<Task> _refreshAll;
    public ObservableCollection<Vehicle> Vehicles { get; } = new();
    public TransportMode[] Modes { get; } = Enum.GetValues<TransportMode>();
    public FuelType[] FuelTypes { get; } = Enum.GetValues<FuelType>();

    // Perjalanan (jarak)
    [ObservableProperty, NotifyPropertyChangedFor(nameof(DistancePreview)), NotifyPropertyChangedFor(nameof(DistancePreviewDetails)), NotifyPropertyChangedFor(nameof(RequiresVehicle)), NotifyPropertyChangedFor(nameof(VehicleHint))] private TransportMode _mode = TransportMode.Motorcycle;
    public bool RequiresVehicle => Mode is TransportMode.Car or TransportMode.Motorcycle;
    public string VehicleHint => RequiresVehicle
        ? "Pilih kendaraan pribadi yang dipakai untuk perjalanan ini."
        : $"Moda {Mode} tidak menggunakan kendaraan pribadi (tidak perlu memilih kendaraan).";
    [ObservableProperty] private Vehicle? _distanceVehicle;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(DistancePreview)), NotifyPropertyChangedFor(nameof(DistancePreviewDetails))] private DateTime _distanceDate = DateTime.Today;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(DistancePreview)), NotifyPropertyChangedFor(nameof(DistancePreviewDetails))] private string _distanceKm = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(DistancePreview)), NotifyPropertyChangedFor(nameof(DistancePreviewDetails))] private string _frequency = "1";

    // Bahan bakar
    [ObservableProperty] private Vehicle? _fuelVehicle;
    [ObservableProperty] private DateTime _fuelDate = DateTime.Today;
    [ObservableProperty] private string _liters = "";
    [ObservableProperty] private string _totalCost = "";

    // Listrik: meter
    [ObservableProperty] private string _kwh = "";

    // Listrik: alat
    public ObservableCollection<ApplianceRow> Appliances { get; } = new();
    [ObservableProperty] private ApplianceRow? _selectedAppliance;
    [ObservableProperty] private bool _isEditingExistingAppliances;

    public InputViewModel(ScopeRunner run, Shell shell, Func<Task> refreshAll)
    {
        _run = run;
        _shell = shell;
        _refreshAll = refreshAll;
        Appliances.Add(NewApplianceRow());
        _shell.PropertyChanged += (_, e) =>
        {
            if (IsEditingExistingAppliances && e.PropertyName is nameof(Shell.SelectedProfile) or nameof(Shell.SelectedMonth))
                ResetAppliances();
        };
    }

    private ApplianceRow NewApplianceRow() => new(() => OnPropertyChanged(nameof(TotalAppliancesKWhText)));
    public string TotalAppliancesKWhText => $"Total estimasi: {Appliances.Sum(a => a.EstimatedKWh ?? 0m):0.##} kWh";

    private void ResetAppliances()
    {
        IsEditingExistingAppliances = false;
        SelectedAppliance = null;
        Appliances.Clear();
        Appliances.Add(NewApplianceRow());
        OnPropertyChanged(nameof(TotalAppliancesKWhText));
    }

    private List<EmissionFactor> _previewFactors = new();

    private (decimal Km, EmissionFactor Factor)? GetDistanceEstimate()
    {
        if (!Num.TryDecimal(DistanceKm, out var km) || km <= 0 ||
            !int.TryParse(Frequency, out var trips) || trips <= 0 || km > decimal.MaxValue / trips)
            return null;

        var activity = new MobilityActivity { TransportMode = Mode, ActivityDate = DistanceDate };
        try
        {
            var total = km * trips;
            var factor = EmissionFactorService.Resolve(_previewFactors, activity);
            return factor.Value > 1 && total > decimal.MaxValue / factor.Value ? null : (total, factor);
        }
        catch (DomainException) { return null; }
    }

    public string DistancePreview => GetDistanceEstimate() is { } result
        ? Num.Kg(result.Km * result.Factor.Value) : "—";

    public string DistancePreviewDetails => GetDistanceEstimate() is { } result
        ? $"Total jarak {result.Km:0.##} km · Faktor {result.Factor.Value:0.####} kgCO₂e/km ({result.Factor.Version})"
        : "Isi jarak dan frekuensi yang valid serta pilih moda dengan faktor emisi yang tersedia.";

    public async Task LoadVehiclesAsync()
    {
        var id = _shell.RequireProfile();
        var p = await _run.RunAsync(sp => ((ProfileService)sp.GetService(typeof(ProfileService))!).GetAsync(id));
        Vehicles.Clear();
        foreach (var v in p?.Vehicles ?? new()) Vehicles.Add(v);
        DistanceVehicle = Vehicles.FirstOrDefault();
        FuelVehicle = Vehicles.FirstOrDefault();
        _previewFactors = await _run.RunAsync(sp => ((EmissionFactorService)sp.GetService(typeof(EmissionFactorService))!).GetAllAsync());
        OnPropertyChanged(nameof(DistancePreview));
        OnPropertyChanged(nameof(DistancePreviewDetails));
    }

    private async Task SaveAsync(Func<ActivityService, Task> action, string ok, Action? clear = null)
    {
        if (await _shell.TryAsync(() => _run.RunAsync(sp => action((ActivityService)sp.GetService(typeof(ActivityService))!)), ok))
        { clear?.Invoke(); await _refreshAll(); _shell.Info(ok); }
    }

    [RelayCommand]
    private Task SaveDistanceAsync() => SaveAsync(s =>
    {
        var usesVehicle = Mode is TransportMode.Car or TransportMode.Motorcycle;
        return s.AddDistanceAsync(new DistanceInput(_shell.RequireProfile(), usesVehicle ? DistanceVehicle?.Id : null, DistanceDate, Mode,
            Num.Decimal(DistanceKm, "Jarak"), Num.Int(Frequency, "Frekuensi")));
    }, "Perjalanan tersimpan dan emisi dihitung.", () => { DistanceKm = ""; Frequency = "1"; });

    [RelayCommand]
    private Task SaveFuelAsync() => SaveAsync(s =>
    {
        var v = FuelVehicle ?? throw new DomainException("Pilih kendaraan.");
        decimal? cost = string.IsNullOrWhiteSpace(TotalCost) ? null : Num.Decimal(TotalCost, "Biaya");
        return s.AddFuelPurchaseAsync(new FuelPurchaseInput(_shell.RequireProfile(), v.Id, FuelDate, v.FuelType, Num.Decimal(Liters, "Liter"), cost));
    }, "Pembelian bahan bakar tersimpan dan emisi dihitung.", () => { Liters = ""; TotalCost = ""; });

    [RelayCommand]
    private Task SaveMeterAsync() => SaveAsync(s =>
        s.AddMeterElectricityAsync(new MeterElectricityInput(_shell.RequireProfile(), _shell.SelectedMonth, Num.Decimal(Kwh, "Total kWh"))),
        "Listrik (meter) tersimpan dan emisi dihitung.", () => Kwh = "");

    [RelayCommand] private void AddAppliance() { Appliances.Add(NewApplianceRow()); OnPropertyChanged(nameof(TotalAppliancesKWhText)); }
    [RelayCommand]
    private void RemoveAppliance()
    {
        if (SelectedAppliance != null) Appliances.Remove(SelectedAppliance);
        if (Appliances.Count == 0) Appliances.Add(NewApplianceRow());
        OnPropertyChanged(nameof(TotalAppliancesKWhText));
    }

    [RelayCommand]
    private async Task LoadExistingAppliancesAsync()
    {
        await _shell.TryAsync(async () =>
        {
            var id = _shell.RequireProfile();
            var month = _shell.SelectedMonth;
            var list = await _run.RunAsync(sp => ((ActivityService)sp.GetService(typeof(ActivityService))!).GetMonthAsync(id, month));
            if (_shell.ProfileId != id || _shell.SelectedMonth != month)
                throw new DomainException("Profil atau bulan berubah. Muat ulang daftar alat untuk pilihan saat ini.");
            var elec = list.OfType<ElectricityUsage>().FirstOrDefault();
            if (elec == null)
                throw new DomainException($"Belum ada catatan listrik pada {_shell.SelectedMonth:MMMM yyyy}.");
            if (elec.InputMethod != ElectricityInputMethod.ApplianceEstimate || elec.Appliances.Count == 0)
                throw new DomainException($"Listrik bulan {_shell.SelectedMonth:MMMM yyyy} memakai metode Meter kWh, bukan estimasi alat.");

            Appliances.Clear();
            foreach (var a in elec.Appliances)
            {
                var row = NewApplianceRow();
                row.Name = a.Name;
                row.PowerWatt = a.PowerWatt.ToString("0.##");
                row.Quantity = a.Quantity.ToString();
                row.HoursPerDay = a.HoursPerDay.ToString("0.##");
                row.DaysUsed = a.DaysUsed.ToString();
                Appliances.Add(row);
            }
            IsEditingExistingAppliances = true;
            OnPropertyChanged(nameof(TotalAppliancesKWhText));
        }, "Daftar alat bulan ini dimuat. Tambah/ubah baris lalu klik 'Simpan semua alat'.");
    }

    [RelayCommand]
    private Task SaveAppliancesAsync()
    {
        var replacing = IsEditingExistingAppliances;
        return SaveAsync(s =>
        {
            var list = Appliances.Select(a => new ApplianceInput(a.Name, Num.Decimal(a.PowerWatt, $"Daya '{a.Name}'"), Num.Int(a.Quantity, $"Jumlah '{a.Name}'"),
                Num.Decimal(a.HoursPerDay, $"Jam/hari '{a.Name}'"), Num.Int(a.DaysUsed, $"Hari pakai '{a.Name}'"))).ToList();
            var input = new ApplianceElectricityInput(_shell.RequireProfile(), _shell.SelectedMonth, list);
            return replacing ? s.ReplaceApplianceElectricityAsync(input) : s.AddApplianceElectricityAsync(input);
        }, replacing ? "Daftar alat diperbarui dan emisi dihitung ulang." : "Listrik (estimasi alat) tersimpan dan emisi dihitung.",
        ResetAppliances);
    }
}
