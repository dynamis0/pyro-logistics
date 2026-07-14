using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace PyroLogistics;

public partial class MainWindow : Window, INotifyPropertyChanged
{
    private readonly Dictionary<(string, string), double> _distances = new();
    private EndpointOption? _selectedStartOption;
    private EndpointOption? _selectedEndOption;
    private string _routeStatus = "等待规划";
    private string _routeSummary = "选择途经站，然后点击“规划最短路线”";
    private string _totalDistanceText = "—";
    private string _capacityText = "224";
    private int _cargoSequence = 2;

    public ObservableCollection<StationItem> Stations { get; } = new();
    public ObservableCollection<EndpointOption> StartOptions { get; } = new();
    public ObservableCollection<EndpointOption> EndOptions { get; } = new();
    public ObservableCollection<RouteLeg> RouteLegs { get; } = new();
    public ObservableCollection<RouteStationStep> RouteStops { get; } = new();
    public ObservableCollection<CargoItem> CargoItems { get; } = new();
    public ICollectionView StationView { get; private set; } = null!;

    public EndpointOption? SelectedStartOption
    {
        get => _selectedStartOption;
        set => SetField(ref _selectedStartOption, value);
    }

    public EndpointOption? SelectedEndOption
    {
        get => _selectedEndOption;
        set => SetField(ref _selectedEndOption, value);
    }

    public int SelectedStopCount => Stations.Count(s => s.IsSelected);
    public int RouteLegCount => RouteLegs.Count;

    public string RouteStatus
    {
        get => _routeStatus;
        set => SetField(ref _routeStatus, value);
    }

    public string RouteSummary
    {
        get => _routeSummary;
        set => SetField(ref _routeSummary, value);
    }

    public string TotalDistanceText
    {
        get => _totalDistanceText;
        set => SetField(ref _totalDistanceText, value);
    }

    public string CapacityText
    {
        get => _capacityText;
        set
        {
            if (SetField(ref _capacityText, value))
                RefreshCargoTotals();
        }
    }

    public double CargoCapacity => (double)Math.Max(0, ParseNumber(CapacityText));
    public double CargoTotal => (double)CargoItems.Sum(i => Math.Max(0, ParseNumber(i.QuantityText)));
    public string CargoTotalText => $"{CargoTotal:0.##} SCU";
    public string CargoUsageText => CargoCapacity <= 0 ? "请输入货舱容量" : $"已使用 {CargoTotal / CargoCapacity * 100:0.#}%";
    public string CargoRemainingText => CargoCapacity - CargoTotal >= 0
        ? $"剩余 {CargoCapacity - CargoTotal:0.##} SCU"
        : $"超载 {CargoTotal - CargoCapacity:0.##} SCU";
    public Brush CargoRemainingBrush => CargoTotal <= CargoCapacity
        ? new SolidColorBrush(Color.FromRgb(125, 225, 166))
        : new SolidColorBrush(Color.FromRgb(255, 107, 114));

    public MainWindow()
    {
        InitializeComponent();
        LoadStations();
        LoadEndpointOptions();
        LoadDistances();

        StationView = CollectionViewSource.GetDefaultView(Stations);
        StationView.Filter = FilterStation;

        SelectedStartOption = StartOptions.First(o => o.Station?.Name == "Stanton Gateway");
        SelectedEndOption = EndOptions.First(o => o.Station?.Name == "Ruin Station");

        AddCargoItem("任务 1", "0");
        DataContext = this;
        PlanCurrentRoute();
    }

    private void LoadStations()
    {
        AddStation("Checkmate Station", "死局空间站", true);
        AddStation("Orbituary", "轨道讣闻站", true);
        AddStation("Patch City", "补丁城空间站", false);
        AddStation("Starlight Service Station", "星光服务站", false);
        AddStation("Gaslight", "煤气灯空间站", true);
        AddStation("Rod's Fuel 'N Supplies", "路德补给站", false);
        AddStation("Rat's Nest", "鼠巢空间站", false);
        AddStation("Endgame", "终局空间站", false);
        AddStation("Dudley & Daughters", "达德利父女空间站", false);
        AddStation("Megumi Refueling", "恩惠加油站", true);
        AddStation("Ruin Station", "废墟空间站", true);
        AddStation("Stanton Gateway", "斯坦顿门户空间站", true);
        AddStation("Nyx Gateway", "尼克斯门户空间站", false);
    }

    private void AddStation(string name, string location, bool hasLoadingDock)
    {
        var station = new StationItem(name, location, hasLoadingDock);
        station.PropertyChanged += Station_PropertyChanged;
        Stations.Add(station);
    }

    private void LoadEndpointOptions()
    {
        StartOptions.Add(new EndpointOption("无起始点", null));
        EndOptions.Add(new EndpointOption("无终点", null));
        foreach (var station in Stations)
        {
            StartOptions.Add(new EndpointOption(station.Name, station));
            EndOptions.Add(new EndpointOption(station.Name, station));
        }
    }

    private void LoadDistances()
    {
        AddDistance("Checkmate Station", "Orbituary", 28);
        AddDistance("Checkmate Station", "Patch City", 10);
        AddDistance("Checkmate Station", "Gaslight", 48);
        AddDistance("Checkmate Station", "Rat's Nest", 53);
        AddDistance("Checkmate Station", "Endgame", 60);
        AddDistance("Checkmate Station", "Megumi Refueling", 65);
        AddDistance("Checkmate Station", "Starlight Service Station", 26);
        AddDistance("Checkmate Station", "Rod's Fuel 'N Supplies", 33);
        AddDistance("Checkmate Station", "Dudley & Daughters", 78);
        AddDistance("Checkmate Station", "Ruin Station", 77);
        AddDistance("Checkmate Station", "Stanton Gateway", 48);
        AddDistance("Checkmate Station", "Nyx Gateway", 58);

        AddDistance("Orbituary", "Patch City", 35);
        AddDistance("Orbituary", "Gaslight", 56);
        AddDistance("Orbituary", "Rat's Nest", 30);
        AddDistance("Orbituary", "Endgame", 86);
        AddDistance("Orbituary", "Megumi Refueling", 71);
        AddDistance("Orbituary", "Starlight Service Station", 2);
        AddDistance("Orbituary", "Rod's Fuel 'N Supplies", 61);
        AddDistance("Orbituary", "Dudley & Daughters", 58);
        AddDistance("Orbituary", "Ruin Station", 52);
        AddDistance("Orbituary", "Stanton Gateway", 60);
        AddDistance("Orbituary", "Nyx Gateway", 48);

        AddDistance("Patch City", "Gaslight", 41);
        AddDistance("Patch City", "Rat's Nest", 57);
        AddDistance("Patch City", "Endgame", 51);
        AddDistance("Patch City", "Megumi Refueling", 74);
        AddDistance("Patch City", "Starlight Service Station", 34);
        AddDistance("Patch City", "Rod's Fuel 'N Supplies", 27);
        AddDistance("Patch City", "Dudley & Daughters", 79);
        AddDistance("Patch City", "Ruin Station", 86);
        AddDistance("Patch City", "Stanton Gateway", 55);
        AddDistance("Patch City", "Nyx Gateway", 56);

        AddDistance("Gaslight", "Rat's Nest", 55);
        AddDistance("Gaslight", "Endgame", 57);
        AddDistance("Gaslight", "Megumi Refueling", 114);
        AddDistance("Gaslight", "Starlight Service Station", 55);
        AddDistance("Gaslight", "Rod's Fuel 'N Supplies", 58);
        AddDistance("Gaslight", "Dudley & Daughters", 61);
        // Calibrated against the Alpha 4.8.3 in-game starmap.
        AddDistance("Gaslight", "Ruin Station", 105.09);
        AddDistance("Gaslight", "Stanton Gateway", 96);
        AddDistance("Gaslight", "Nyx Gateway", 33);

        AddDistance("Rat's Nest", "Endgame", 101);
        AddDistance("Rat's Nest", "Megumi Refueling", 99);
        AddDistance("Rat's Nest", "Starlight Service Station", 31);
        AddDistance("Rat's Nest", "Rod's Fuel 'N Supplies", 84);
        AddDistance("Rat's Nest", "Dudley & Daughters", 29);
        AddDistance("Rat's Nest", "Ruin Station", 56);
        AddDistance("Rat's Nest", "Stanton Gateway", 90);
        AddDistance("Rat's Nest", "Nyx Gateway", 30);

        AddDistance("Endgame", "Megumi Refueling", 108);
        AddDistance("Endgame", "Starlight Service Station", 84);
        AddDistance("Endgame", "Rod's Fuel 'N Supplies", 35);
        AddDistance("Endgame", "Dudley & Daughters", 115);
        AddDistance("Endgame", "Ruin Station", 136);
        AddDistance("Endgame", "Stanton Gateway", 87);
        AddDistance("Endgame", "Nyx Gateway", 88);

        AddDistance("Megumi Refueling", "Starlight Service Station", 70);
        AddDistance("Megumi Refueling", "Rod's Fuel 'N Supplies", 74);
        AddDistance("Megumi Refueling", "Dudley & Daughters", 128);
        AddDistance("Megumi Refueling", "Ruin Station", 78);
        AddDistance("Megumi Refueling", "Stanton Gateway", 22);
        AddDistance("Megumi Refueling", "Nyx Gateway", 117);

        AddDistance("Starlight Service Station", "Rod's Fuel 'N Supplies", 59);
        AddDistance("Starlight Service Station", "Dudley & Daughters", 59);
        AddDistance("Starlight Service Station", "Ruin Station", 54);
        AddDistance("Starlight Service Station", "Stanton Gateway", 59);
        AddDistance("Starlight Service Station", "Nyx Gateway", 47);

        AddDistance("Rod's Fuel 'N Supplies", "Dudley & Daughters", 105);
        AddDistance("Rod's Fuel 'N Supplies", "Ruin Station", 108);
        AddDistance("Rod's Fuel 'N Supplies", "Stanton Gateway", 52);
        AddDistance("Rod's Fuel 'N Supplies", "Nyx Gateway", 81);

        AddDistance("Dudley & Daughters", "Ruin Station", 78);
        AddDistance("Dudley & Daughters", "Stanton Gateway", 119);
        AddDistance("Dudley & Daughters", "Nyx Gateway", 28);

        AddDistance("Ruin Station", "Stanton Gateway", 83);
        AddDistance("Ruin Station", "Nyx Gateway", 86);

        AddDistance("Stanton Gateway", "Nyx Gateway", 103);
    }

    private void AddDistance(string a, string b, double distance)
    {
        _distances[(a, b)] = distance;
        _distances[(b, a)] = distance;
    }

    private double GetDistance(string a, string b)
    {
        if (a == b) return 0;
        return _distances.TryGetValue((a, b), out var distance) ? distance : 50;
    }

    private void PlanCurrentRoute()
    {
        var start = SelectedStartOption?.Station?.Name;
        var end = SelectedEndOption?.Station?.Name;
        var stops = Stations
            .Where(s => s.IsSelected && s.Name != start && s.Name != end)
            .Select(s => s.Name)
            .ToList();

        var route = OptimizeRoute(start, end, stops);
        RouteLegs.Clear();
        RouteStops.Clear();
        double total = 0;

        if (route.Count == 0)
        {
            TotalDistanceText = "0 Gm";
            RouteStatus = "等待选择任务站";
            RouteSummary = "起点和终点均为“无”时，请至少选择一个任务站";
            OnPropertyChanged(nameof(RouteLegCount));
            return;
        }

        for (var i = 0; i < route.Count; i++)
        {
            double? distanceToNext = null;
            if (i < route.Count - 1)
            {
                distanceToNext = GetDistance(route[i], route[i + 1]);
                total += distanceToNext.Value;
                RouteLegs.Add(new RouteLeg(i + 1, route[i], route[i + 1], distanceToNext.Value));
            }

            var station = Stations.First(s => s.Name == route[i]);
            var role = GetRouteRole(i, route.Count, start, end);
            RouteStops.Add(new RouteStationStep(i + 1, station.Name, station.Location, role, distanceToNext, i == route.Count - 1));
        }

        TotalDistanceText = RouteLegs.Count == 0 ? "0 Gm" : $"{total:0.##} Gm";
        RouteStatus = $"已优化 · {DateTime.Now:HH:mm}";
        RouteSummary = string.Join("  →  ", route);
        OnPropertyChanged(nameof(RouteLegCount));
    }

    private static string GetRouteRole(int index, int routeCount, string? start, string? end)
    {
        if (routeCount == 1)
        {
            if (start is not null && end is not null) return "起终点";
            if (start is not null) return "起点";
            if (end is not null) return "终点";
            return "任务站";
        }

        if (index == 0) return start is null ? "自动首站" : "起点";
        if (index == routeCount - 1) return end is null ? "自动末站" : "终点";
        return "途经";
    }

    private List<string> OptimizeRoute(string? start, string? end, IReadOnlyList<string> stops)
    {
        if (stops.Count == 0)
        {
            if (start is null && end is null) return new List<string>();
            if (start is null) return new List<string> { end! };
            if (end is null || start == end) return new List<string> { start };
            return new List<string> { start, end };
        }

        var count = stops.Count;
        var stateCount = 1 << count;
        var dp = new double[stateCount, count];
        var previous = new int[stateCount, count];

        for (var mask = 0; mask < stateCount; mask++)
        for (var i = 0; i < count; i++)
        {
            dp[mask, i] = double.PositiveInfinity;
            previous[mask, i] = -1;
        }

        for (var i = 0; i < count; i++)
            dp[1 << i, i] = start is null ? 0 : GetDistance(start, stops[i]);

        for (var mask = 1; mask < stateCount; mask++)
        {
            for (var last = 0; last < count; last++)
            {
                if ((mask & (1 << last)) == 0 || double.IsPositiveInfinity(dp[mask, last]))
                    continue;

                for (var next = 0; next < count; next++)
                {
                    if ((mask & (1 << next)) != 0) continue;
                    var nextMask = mask | (1 << next);
                    var candidate = dp[mask, last] + GetDistance(stops[last], stops[next]);
                    if (candidate < dp[nextMask, next])
                    {
                        dp[nextMask, next] = candidate;
                        previous[nextMask, next] = last;
                    }
                }
            }
        }

        var fullMask = stateCount - 1;
        var bestLast = 0;
        var bestDistance = double.PositiveInfinity;
        for (var last = 0; last < count; last++)
        {
            var candidate = dp[fullMask, last] + (end is null ? 0 : GetDistance(stops[last], end));
            if (candidate < bestDistance)
            {
                bestDistance = candidate;
                bestLast = last;
            }
        }

        var reversed = new List<int>();
        var currentMask = fullMask;
        var current = bestLast;
        while (current >= 0)
        {
            reversed.Add(current);
            var prior = previous[currentMask, current];
            currentMask ^= 1 << current;
            current = prior;
        }
        reversed.Reverse();

        var result = new List<string>();
        if (start is not null) result.Add(start);
        result.AddRange(reversed.Select(index => stops[index]));
        if (end is not null) result.Add(end);
        return result;
    }

    private bool FilterStation(object item)
    {
        if (item is not StationItem station) return false;
        var query = SearchBox?.Text?.Trim() ?? string.Empty;
        if (query.Length == 0) return true;
        return station.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
               || station.Location.Contains(query, StringComparison.OrdinalIgnoreCase)
               || station.Tag.Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    private void SearchBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        => StationView?.Refresh();

    private void Station_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(StationItem.IsSelected))
            OnPropertyChanged(nameof(SelectedStopCount));
    }

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var station in Stations) station.IsSelected = true;
    }

    private void SelectLoadingDock_Click(object sender, RoutedEventArgs e)
    {
        foreach (var station in Stations) station.IsSelected = station.HasLoadingDock;
    }

    private void ClearSelection_Click(object sender, RoutedEventArgs e)
    {
        foreach (var station in Stations) station.IsSelected = false;
    }

    private void PlanRoute_Click(object sender, RoutedEventArgs e) => PlanCurrentRoute();

    private void SwapEndpoints_Click(object sender, RoutedEventArgs e)
    {
        var startStation = SelectedStartOption?.Station;
        var endStation = SelectedEndOption?.Station;
        SelectedStartOption = StartOptions.First(o => o.Station == endStation);
        SelectedEndOption = EndOptions.First(o => o.Station == startStation);
    }

    private void CopyRoute_Click(object sender, RoutedEventArgs e)
    {
        if (RouteStops.Count == 0)
        {
            MessageBox.Show("当前没有可复制的航段。", "复制路线", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var builder = new StringBuilder();
        builder.AppendLine("派罗物流路线");
        if (RouteLegs.Count == 0)
            builder.AppendLine($"1. {RouteStops[0].Name}");
        else
            foreach (var leg in RouteLegs)
                builder.AppendLine($"{leg.Number}. {leg.From} → {leg.To}  {leg.DistanceText}");
        builder.AppendLine($"总距离：{TotalDistanceText}");
        Clipboard.SetText(builder.ToString());
        RouteStatus = "路线已复制";
    }

    private void AddCargo_Click(object sender, RoutedEventArgs e)
        => AddCargoItem($"任务 {_cargoSequence++}", "0");

    private void AddCargoItem(string name, string quantity)
    {
        var item = new CargoItem(name, quantity);
        item.PropertyChanged += CargoItem_PropertyChanged;
        CargoItems.Add(item);
        RefreshCargoTotals();
    }

    private void RemoveCargo_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: CargoItem item })
        {
            item.PropertyChanged -= CargoItem_PropertyChanged;
            CargoItems.Remove(item);
            RefreshCargoTotals();
        }
    }

    private void CargoItem_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CargoItem.QuantityText))
            RefreshCargoTotals();
    }

    private void RefreshCargoTotals()
    {
        OnPropertyChanged(nameof(CargoCapacity));
        OnPropertyChanged(nameof(CargoTotal));
        OnPropertyChanged(nameof(CargoTotalText));
        OnPropertyChanged(nameof(CargoUsageText));
        OnPropertyChanged(nameof(CargoRemainingText));
        OnPropertyChanged(nameof(CargoRemainingBrush));
    }

    private static decimal ParseNumber(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return 0;
        if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out var current)) return current;
        return decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var invariant) ? invariant : 0;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(name);
        return true;
    }
}

public sealed class EndpointOption
{
    public string DisplayName { get; }
    public StationItem? Station { get; }

    public EndpointOption(string displayName, StationItem? station)
        => (DisplayName, Station) = (displayName, station);
}

public sealed class StationItem : INotifyPropertyChanged
{
    private bool _isSelected;
    public string Name { get; }
    public string Location { get; }
    public string Tag { get; }
    public bool HasLoadingDock { get; }
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value) return;
            _isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }

    public StationItem(string name, string location, bool hasLoadingDock)
        => (Name, Location, Tag, HasLoadingDock) = (name, location,
            hasLoadingDock ? "有外部货梯" : "无外部货梯", hasLoadingDock);

    public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed class CargoItem : INotifyPropertyChanged
{
    private string _name;
    private string _quantityText;

    public string Name
    {
        get => _name;
        set
        {
            if (_name == value) return;
            _name = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
        }
    }

    public string QuantityText
    {
        get => _quantityText;
        set
        {
            if (_quantityText == value) return;
            _quantityText = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(QuantityText)));
        }
    }

    public CargoItem(string name, string quantityText) => (_name, _quantityText) = (name, quantityText);
    public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed class RouteLeg
{
    public int Number { get; }
    public string From { get; }
    public string To { get; }
    public double Distance { get; }
    public string RouteText => $"{From}  →  {To}";
    public string DistanceText => $"{Distance:0.##} Gm";
    public string KmText => $"约 {Distance * 100:0.#} 万公里";

    public RouteLeg(int number, string from, string to, double distance)
        => (Number, From, To, Distance) = (number, from, to, distance);
}

public sealed class RouteStationStep
{
    public int Number { get; }
    public string Name { get; }
    public string ChineseName { get; }
    public string Role { get; }
    public double? DistanceToNext { get; }
    public bool IsLast { get; }
    public bool HasNext => DistanceToNext.HasValue;
    public string DistanceText => DistanceToNext.HasValue ? $"{DistanceToNext.Value:0.##} Gm" : string.Empty;
    public string KmText => DistanceToNext.HasValue ? $"约 {DistanceToNext.Value * 100:0.#} 万公里" : string.Empty;

    public RouteStationStep(int number, string name, string chineseName, string role, double? distanceToNext, bool isLast)
        => (Number, Name, ChineseName, Role, DistanceToNext, IsLast) = (number, name, chineseName, role, distanceToNext, isLast);
}
