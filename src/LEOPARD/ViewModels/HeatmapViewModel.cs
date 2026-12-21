using System.Collections.ObjectModel;

namespace LEOPARD.ViewModels;

public sealed class HeatmapCellViewModel(string hour, int count, string color)
{
    public string Hour { get; } = hour;
    public int Count { get; } = count;
    public string Color { get; } = color;
    public string Tooltip => $"{Hour}:00 · {Count} завершених сеансів за 30 днів";
}

public sealed class HeatmapDayViewModel(string day)
{
    public string Day { get; } = day;
    public ObservableCollection<HeatmapCellViewModel> Cells { get; } = [];
}
