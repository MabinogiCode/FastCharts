using System;
using System.Collections.Generic;
using System.Linq;
using FastCharts.Core;
using FastCharts.Core.Axes;
using FastCharts.Core.Axes.Ticks;
using FastCharts.Core.Finance;
using FastCharts.Core.Primitives;
using FastCharts.Core.Resampling;
using FastCharts.Core.Series;
using FastCharts.Core.Utilities;
using FastCharts.Rendering.Skia;
using Xunit;

namespace FastCharts.Core.Tests;

public class AuditNumericsAndRobustnessTests
{
    [Fact]
    public void DateTickerHandlesPre1899HistoricalDatesWithoutClamping()
    {
        var ticker = new DateTicker();
        var min = new DateTime(1850, 1, 1).ToOADate();
        var max = new DateTime(1860, 1, 1).ToOADate();

        var ticks = ticker.GetTicks(new FRange(min, max), approxStep: 365.0);

        Assert.NotEmpty(ticks);
        Assert.All(ticks, t => Assert.True(t >= min && t <= max));
        Assert.InRange(DateTime.FromOADate(ticks[0]).Year, 1850, 1860);
    }

    [Fact]
    public void DateTickerGeneratesSubMinuteTicksOnThirtySecondSpan()
    {
        var ticker = new DateTicker();
        var start = new DateTime(2025, 6, 1, 12, 0, 0).ToOADate();
        var end = new DateTime(2025, 6, 1, 12, 0, 30).ToOADate();

        var ticks = ticker.GetTicks(new FRange(start, end), approxStep: 5.0 / 86400.0);

        Assert.True(ticks.Count >= 3);
        Assert.Equal(ticks.OrderBy(t => t), ticks);
    }

    [Theory]
    [InlineData(double.NaN, 10.0)]
    [InlineData(0.0, double.NaN)]
    [InlineData(double.NegativeInfinity, 10.0)]
    [InlineData(0.0, double.PositiveInfinity)]
    public void CategoryTickerHandlesNonFiniteRangesGracefully(double min, double max)
    {
        var ticker = new CategoryTicker(new[] { "A", "B", "C" });

        var ticks = ticker.GetTicks(new FRange(min, max), approxStep: 1.0);

        Assert.Empty(ticks);
    }

    [Theory]
    [InlineData(double.NaN, 100.0)]
    [InlineData(1.0, double.PositiveInfinity)]
    [InlineData(1e-300, 1e300)]
    public void LogarithmicTickerTerminatesOnExtremeAndNonFiniteRanges(double min, double max)
    {
        var ticker = new LogarithmicTicker(10.0);

        var ticks = ticker.GetTicks(new FRange(min, max), approxStep: 1.0);

        if (double.IsNaN(min) || double.IsInfinity(max))
        {
            Assert.Empty(ticks);
        }
        else
        {
            Assert.NotEmpty(ticks);
            Assert.True(ticks.Count <= 20);
        }
    }

    [Theory]
    [InlineData(double.NaN, 10.0)]
    [InlineData(0.0, double.PositiveInfinity)]
    [InlineData(-1e308, 1e308)]
    public void NiceTickerTerminatesOnExtremeAndNonFiniteRanges(double min, double max)
    {
        var ticker = new NiceTicker();

        var ticks = ticker.GetTicks(new FRange(min, max), approxStep: 1.0);

        if (double.IsNaN(min) || double.IsInfinity(max))
        {
            Assert.Empty(ticks);
        }
        else
        {
            Assert.True(ticks.Count <= 100);
        }
    }

    [Fact]
    public void AxisCoordinatesToNormalizedOnLogAxisPreservesNaN()
    {
        var axis = new LogarithmicAxis();
        axis.SetVisibleRange(1.0, 1000.0);

        var result = AxisCoordinates.ToNormalized(axis, double.NaN);

        Assert.True(double.IsNaN(result));
    }

    [Fact]
    public void LineSeriesWithNaNGapLeavesMiddleGapUnpaintedOnLinearAndLogAxes()
    {
        using var linearModel = new ChartModel();
        var linearSeries = new LineSeries(new[]
        {
            new PointD(0, 50),
            new PointD(2, 50),
            new PointD(5, double.NaN),
            new PointD(8, 50),
            new PointD(10, 50)
        })
        {
            PaletteIndex = 0,
            StrokeThickness = 4.0
        };
        linearModel.AddSeries(linearSeries);
        linearModel.XAxis.VisibleRange = new FRange(0, 10);
        linearModel.YAxis.VisibleRange = new FRange(0, 100);
        var seriesColor = linearModel.Theme.SeriesPalette[0];

        using var renderer = new SkiaChartRenderer();
        using var bmp = renderer.RenderToBitmap(linearModel, 400, 300);

        var centerPixel = bmp.GetPixel(200, 150);
        var matchesSeriesColor = Math.Abs(centerPixel.Red - seriesColor.R) < 15
            && Math.Abs(centerPixel.Green - seriesColor.G) < 15
            && Math.Abs(centerPixel.Blue - seriesColor.B) < 15;
        Assert.False(matchesSeriesColor, "NaN gap must break the line instead of bridging across the center");

        using var logModel = new ChartModel();
        logModel.SetYAxisLogarithmic();
        logModel.AddSeries(new LineSeries(new[]
        {
            new PointD(0, 10),
            new PointD(2, 10),
            new PointD(5, double.NaN),
            new PointD(8, 10),
            new PointD(10, 10)
        })
        {
            PaletteIndex = 0,
            StrokeThickness = 4.0
        });
        logModel.XAxis.VisibleRange = new FRange(0, 10);
        logModel.YAxis.SetVisibleRange(1, 100);

        using var logBmp = renderer.RenderToBitmap(logModel, 400, 300);
        var logCenter = logBmp.GetPixel(200, 150);
        var matchesLogSeriesColor = Math.Abs(logCenter.Red - seriesColor.R) < 15
            && Math.Abs(logCenter.Green - seriesColor.G) < 15
            && Math.Abs(logCenter.Blue - seriesColor.B) < 15;
        Assert.False(matchesLogSeriesColor, "NaN gap must also break the line on a logarithmic axis");
    }

    [Fact]
    public void DataHelperGetMinMaxOnAllNaNReturnsZeroRange()
    {
        var data = new[] { new PointD(double.NaN, double.NaN), new PointD(double.PositiveInfinity, double.NegativeInfinity) };

        var (min, max) = DataHelper.GetMinMax(data, p => p.X);

        Assert.Equal(0.0, min);
        Assert.Equal(0.0, max);
    }

    [Fact]
    public void LttbResamplerAndSmaRecoverAfterNaNValues()
    {
        var points = new List<PointD>();
        for (var i = 0; i < 200; i++)
        {
            var y = i == 50 ? double.NaN : Math.Sin(i * 0.1) * 10.0;
            points.Add(new PointD(i, y));
        }

        var resampler = new LttbResampler();
        var resampled = resampler.Resample(points, 40);

        Assert.NotEmpty(resampled);
        Assert.All(resampled, p => Assert.True(!double.IsNaN(p.Y)));

        var sma = Indicators.Sma(points, 5);
        Assert.NotEmpty(sma.Data);
        Assert.NotEqual(double.NaN, sma.Data.Last().Y);
    }

    [Fact]
    public void BollingerBandsSlidingWindowMatchesExactStandardDeviation()
    {
        var candles = new List<OhlcPoint>();
        for (var i = 0; i < 100; i++)
        {
            var close = 100.0 + (Math.Sin(i * 0.25) * 10.0) + (i * 0.3);
            candles.Add(new OhlcPoint(i, close - 1, close + 2, close - 2, close));
        }

        var ohlc = new OhlcSeries(candles);
        const int period = 20;
        const double k = 2.0;

        var result = Indicators.BollingerBands(ohlc, period, k);

        Assert.Equal(100 - period + 1, result.Band.Data.Count);
        for (var i = period - 1; i < candles.Count; i++)
        {
            var window = candles.Skip(i - period + 1).Take(period).Select(c => c.Close).ToArray();
            var mean = window.Average();
            var variance = window.Average(v => (v - mean) * (v - mean));
            var std = Math.Sqrt(variance);

            var bandPt = result.Band.Data[i - (period - 1)];
            Assert.InRange(bandPt.YHigh, (mean + (k * std)) - (1e-9), (mean + (k * std)) + (1e-9));
            Assert.InRange(bandPt.YLow, (mean - (k * std)) - (1e-9), (mean - (k * std)) + (1e-9));
        }
    }

    [Fact]
    public void StreamingLineSeriesEnforcesPositiveMaxPointCountAndMaintainsRingOrder()
    {
        var streaming = new StreamingLineSeries();
        Action invalid = () => streaming.MaxPointCount = 0;
        Assert.Throws<ArgumentOutOfRangeException>(invalid);

        streaming.MaxPointCount = 1000;
        for (var i = 0; i < 50_000; i++)
        {
            streaming.AppendPoint(new PointD(i, i * 2.0));
        }

        Assert.Equal(1000, streaming.PointCount);
        Assert.Equal(49_000, streaming.Data[0].X);
        Assert.Equal(49_999, streaming.Data[999].X);
        Assert.Equal(99_998, streaming.Data[999].Y);
    }

    [Fact]
    public void StreamingLineSeriesRollingWindowTrimsExpiredPoints()
    {
        var streaming = new StreamingLineSeries
        {
            MaxPointCount = 100_000,
            RollingWindowDuration = TimeSpan.FromSeconds(10)
        };

        var baseTime = new DateTime(2025, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        for (var s = 0; s <= 30; s++)
        {
            streaming.AppendPoint(new PointD(baseTime.AddSeconds(s).ToOADate(), s));
        }

        Assert.Equal(11, streaming.PointCount);
        Assert.Equal(20, streaming.Data[0].Y);
        Assert.Equal(30, streaming.Data[streaming.PointCount - 1].Y);
    }
}
