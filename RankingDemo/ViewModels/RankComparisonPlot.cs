using OxyPlot;
using OxyPlot.Annotations;
using OxyPlot.Axes;
using OxyPlot.Series;
using OxyPlot.Wpf;
using System.IO;
using RankedRow = RankingDemo.Wpf.ViewModels.MainViewModel.RankedRow;

namespace RankingDemo.Wpf.ViewModels;

internal static class RankComparisonPlot
{
    private const int MaxDirectLabels = 16;

    private static readonly OxyColor Ink = OxyColor.FromRgb(32, 47, 60);
    private static readonly OxyColor GridLine = OxyColor.FromRgb(221, 228, 232);
    private static readonly OxyColor Unchanged = OxyColor.FromRgb(140, 154, 164);
    private static readonly OxyColor[] Highlights =
    [
        OxyColor.FromRgb(0, 108, 122),
        OxyColor.FromRgb(172, 76, 23),
        OxyColor.FromRgb(88, 71, 142),
        OxyColor.FromRgb(45, 106, 63),
        OxyColor.FromRgb(155, 56, 84)
    ];

    public static PlotModel Create(
        string queryId,
        IReadOnlyList<RankedRow> pointwise,
        IReadOnlyList<RankedRow> pairwise,
        IReadOnlyList<RankedRow> listwise)
    {
        var pairwiseByInput = pairwise.ToDictionary(row => row.InputIndex);
        var listwiseByInput = listwise.ToDictionary(row => row.InputIndex);
        var repeatedNames = pointwise.GroupBy(row => row.DocId)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToHashSet();

        var ranks = pointwise.Select(row =>
        {
            var pairwiseRank = pairwiseByInput[row.InputIndex].Position;
            var listwiseRank = listwiseByInput[row.InputIndex].Position;
            var name = repeatedNames.Contains(row.DocId) ? $"{row.DocId} [{row.InputIndex + 1}]" : row.DocId;
            return new RankPath(name, row.Position, pairwiseRank, listwiseRank);
        }).ToList();

        int changedCount = ranks.Count(rank => rank.HasDifference);
        var plot = new PlotModel
        {
            Title = "Helyezések módszerenként",
            Subtitle = changedCount == 0
                ? $"{queryId}  |  Azonos sorrend"
                : $"{queryId}  |  Eltérő helyezések: {changedCount}/{ranks.Count}",
            Background = OxyColors.White,
            TextColor = Ink,
            PlotAreaBorderThickness = new OxyThickness(0),
            DefaultFont = "Segoe UI",
            DefaultFontSize = 13,
            Padding = new OxyThickness(16, 12, 16, 12)
        };

        bool showLabels = ranks.Count <= MaxDirectLabels;
        var methods = new CategoryAxis
        {
            Position = AxisPosition.Top,
            IsTickCentered = true,
            Minimum = -0.16,
            Maximum = showLabels ? 2.72 : 2.16,
            IsPanEnabled = false,
            IsZoomEnabled = false,
            TickStyle = TickStyle.None
        };
        methods.Labels.AddRange(["Pointwise", "Pairwise", "Listwise"]);
        plot.Axes.Add(methods);
        plot.Axes.Add(new LinearAxis
        {
            Position = AxisPosition.Left,
            Title = "Helyezés",
            StartPosition = 1,
            EndPosition = 0,
            Minimum = 0.5,
            Maximum = ranks.Count + 0.5,
            AbsoluteMinimum = 0.5,
            AbsoluteMaximum = ranks.Count + 0.5,
            MinimumMajorStep = 1,
            MajorGridlineStyle = LineStyle.Solid,
            MajorGridlineColor = GridLine,
            StringFormat = "0",
            TickStyle = TickStyle.None
        });

        int highlightIndex = 0;
        foreach (var rank in ranks.OrderBy(rank => rank.HasDifference))
        {
            var color = rank.HasDifference ? Highlights[highlightIndex % Highlights.Length] : Unchanged;
            bool alternateStyle = rank.HasDifference && highlightIndex % 2 != 0;
            var series = new LineSeries
            {
                Title = rank.Name,
                Color = color,
                StrokeThickness = rank.HasDifference ? 2.8 : 1.5,
                LineStyle = alternateStyle ? LineStyle.Dash : LineStyle.Solid,
                MarkerType = alternateStyle ? MarkerType.Square : MarkerType.Circle,
                MarkerSize = rank.HasDifference ? 4.5 : 3,
                MarkerFill = color,
                MarkerStrokeThickness = 0,
                CanTrackerInterpolatePoints = false,
                TrackerFormatString = "{0}\n{2}\nHelyezés: {4:0}"
            };
            series.Points.AddRange([new(0, rank.Pointwise), new(1, rank.Pairwise), new(2, rank.Listwise)]);
            plot.Series.Add(series);

            if (showLabels)
            {
                plot.Annotations.Add(new TextAnnotation
                {
                    Text = rank.Name.Length > 28 ? rank.Name[..27] + "…" : rank.Name,
                    TextPosition = new DataPoint(2.05, rank.Listwise),
                    TextHorizontalAlignment = HorizontalAlignment.Left,
                    TextVerticalAlignment = VerticalAlignment.Middle,
                    TextColor = Ink,
                    FontWeight = rank.HasDifference ? FontWeights.Bold : FontWeights.Normal,
                    Stroke = OxyColors.Transparent,
                    Padding = new OxyThickness(0)
                });
            }

            if (rank.HasDifference)
            {
                highlightIndex++;
            }
        }

        return plot;
    }

    public static byte[] RenderPng(
        string queryId,
        IReadOnlyList<RankedRow> pointwise,
        IReadOnlyList<RankedRow> pairwise,
        IReadOnlyList<RankedRow> listwise)
    {
        var plot = Create(queryId, pointwise, pairwise, listwise);
        plot.DefaultFontSize = 23;
        plot.TitleFontSize = 32;
        plot.SubtitleFontSize = 22;
        using var buffer = new MemoryStream();
        new PngExporter { Width = 1600, Height = 900 }.Export(plot, buffer);
        return buffer.ToArray();
    }

    private sealed record RankPath(string Name, int Pointwise, int Pairwise, int Listwise)
    {
        public bool HasDifference => Pointwise != Pairwise || Pairwise != Listwise;
    }
}
