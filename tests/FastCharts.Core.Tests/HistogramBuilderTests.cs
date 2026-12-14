using System;
using System.Linq;

using FastCharts.Core;
using FastCharts.Core.Series;


using Xunit;

namespace FastCharts.Core.Tests;

public class HistogramBuilderTests
{
    [Fact]
    public void BuildBinsValuesIntoRequestedBinCount()
    {
        // 0..9 (10 values) into 5 bins: every value is counted, exactly 5 bars produced.
        var values = Enumerable.Range(0, 10).Select(i => (double)i);

        var series = HistogramBuilder.Build(values, binCount: 5);

        Assert.Equal(5, series.Data.Count);
        Assert.Equal(10, series.Data.Sum(b => b.Y));
        Assert.NotNull(series.Width);
        Assert.InRange(series.Width!.Value, (9.0 / 5.0) - (1e-12), (9.0 / 5.0) + (1e-12)); // range/bins
    }

    [Fact]
    public void BuildBarWidthEqualsBinWidthAndCountsAreExact()
    {
        var values = new double[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };

        var series = HistogramBuilder.Build(values, binCount: 5);

        var binWidth = (10.0 - 0.0) / 5.0; // 2.0
        Assert.Equal(binWidth, series.Width);
        Assert.Equal(values.Length, series.Data.Sum(b => b.Y)); // every sample counted once
        // First bar centered on first bin.
        Assert.Equal(0 + (0.5 * binWidth), series.Data[0].X);
    }

    [Fact]
    public void BuildMaxValueLandsInLastBin()
    {
        var values = new double[] { 0, 10 };

        var series = HistogramBuilder.Build(values, binCount: 2);

        Assert.Equal(2, series.Data.Count);
        Assert.Equal(1, series.Data[0].Y); // the 0
        Assert.Equal(1, series.Data[1].Y); // the 10 clamps into last bin, not a 3rd bin
    }

    [Fact]
    public void BuildAllIdenticalValuesProducesSingleBar()
    {
        var values = Enumerable.Repeat(7.0, 25);

        var series = HistogramBuilder.Build(values);

        Assert.Single(series.Data);
        Assert.Equal(7.0, series.Data[0].X);
        Assert.Equal(25, series.Data[0].Y);
        Assert.Equal(1.0, series.Width);
    }

    [Fact]
    public void BuildEmptyInputProducesEmptySeries()
    {
        var series = HistogramBuilder.Build(Array.Empty<double>());

        Assert.True(series.IsEmpty);
        Assert.Empty(series.Data);
    }

    [Fact]
    public void BuildIgnoresNaNAndInfinity()
    {
        var values = new double[] { 1, 2, double.NaN, 3, double.PositiveInfinity, 4, double.NegativeInfinity };

        var series = HistogramBuilder.Build(values, binCount: 3);

        // Only 1,2,3,4 are finite => 4 samples counted.
        Assert.Equal(4, series.Data.Sum(b => b.Y));
    }

    [Fact]
    public void BuildAutoBinCountFollowsSturgesRule()
    {
        // Sturges: ceil(log2(n) + 1). n=100 => ceil(6.64+1)=8.
        var values = Enumerable.Range(0, 100).Select(i => (double)i);

        var series = HistogramBuilder.Build(values);

        Assert.Equal(8, series.Data.Count);
    }

    [Fact]
    public void BuildNullThrows()
    {
        Action act = () => HistogramBuilder.Build(null!);

        Assert.Throws<ArgumentNullException>(act);
    }

    [Fact]
    public void AddHistogramAddsSeriesAndReturnsIt()
    {
        var model = new ChartModel();
        var values = Enumerable.Range(0, 50).Select(i => (double)i);

        var series = model.AddHistogram(values, binCount: 10, title: "Dist");

        Assert.NotNull(series);
        Assert.Equal("Dist", series.Title);
        Assert.Contains(series, model.Series);
        Assert.Equal(10, series.Data.Count);
    }
}
