using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using WaferVision.Models;

namespace WaferVision.ViewModels;

public partial class StatisticsViewModel : ObservableObject
{
    [ObservableProperty]
    private ISeries[] _defectPieSeries = [];

    [ObservableProperty]
    private ISeries[] _defectBarSeries = [];

    [ObservableProperty]
    private Axis[] _barXAxes = [];

    [ObservableProperty]
    private Axis[] _barYAxes = [];

    [ObservableProperty]
    private int _totalDefects;

    [ObservableProperty]
    private string _summaryText = "No data. Run detection first.";

    public void UpdateFromResults(List<DefectResult> results)
    {
        if (results.Count == 0)
        {
            SummaryText = "No defects detected. Generate a sample and run detection.";
            TotalDefects = 0;
            DefectPieSeries = [];
            DefectBarSeries = [];
            return;
        }

        TotalDefects = results.Count;

        var grouped = results
            .GroupBy(r => r.Type)
            .ToDictionary(g => g.Key, g => g.Count());

        var colors = new Dictionary<DefectType, SKColor>
        {
            [DefectType.Scratch] = SKColors.Red,
            [DefectType.Particle] = SKColors.Yellow,
            [DefectType.Crack] = SKColors.Orange,
            [DefectType.Stain] = SKColors.Magenta,
            [DefectType.Edge] = SKColors.Cyan,
            [DefectType.EdgeCrack] = new SKColor(255, 100, 100)
        };

        // Pie chart
        DefectPieSeries = grouped.Select(kv => new PieSeries<int>
        {
            Values = new[] { kv.Value },
            Name = kv.Key.ToString(),
            Fill = new SolidColorPaint(colors.GetValueOrDefault(kv.Key, SKColors.Gray)),
            DataLabelsSize = 14,
            DataLabelsPaint = new SolidColorPaint(SKColors.White),
            DataLabelsFormatter = p => $"{kv.Key}: {kv.Value}"
        } as ISeries).ToArray();

        // Bar chart
        var types = Enum.GetValues<DefectType>();
        var counts = types.Select(t => grouped.GetValueOrDefault(t, 0)).ToArray();

        DefectBarSeries = new ISeries[]
        {
            new ColumnSeries<int>
            {
                Values = counts,
                Fill = new SolidColorPaint(new SKColor(0, 122, 204)),
                Name = "Count"
            }
        };

        BarXAxes = new Axis[]
        {
            new Axis
            {
                Labels = types.Select(t => t.ToString()).ToArray(),
                LabelsPaint = new SolidColorPaint(SKColors.White),
                TextSize = 12
            }
        };

        BarYAxes = new Axis[]
        {
            new Axis
            {
                LabelsPaint = new SolidColorPaint(SKColors.White),
                TextSize = 12
            }
        };

        var avgConf = results.Average(r => r.Confidence);
        SummaryText = $"Total: {TotalDefects} defects | Avg confidence: {avgConf:P1} | " +
                      string.Join(", ", grouped.Select(kv => $"{kv.Key}: {kv.Value}"));
    }
}
