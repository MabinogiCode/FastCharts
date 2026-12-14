using FastCharts.Core;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using FastCharts.Rendering.Skia.Helpers;
using Xunit;

namespace FastCharts.Core.Tests;

/// <summary>
/// Tests for SeriesColorResolver to ensure the extracted static method works correctly.
/// </summary>
public class SeriesColorResolverTests
{
    private readonly ChartModel _testModel;
    private readonly ColorRgba[] _testPalette;

    public SeriesColorResolverTests()
    {
        _testModel = new ChartModel();
        _testPalette = new[]
        {
            new ColorRgba(255, 0, 0), // Red
            new ColorRgba(0, 255, 0), // Green
            new ColorRgba(0, 0, 255)  // Blue
        };
    }

    [Fact]
    public void ResolveSeriesColorWithNullPaletteReturnsPrimaryColor()
    {
        // Arrange
        var series = new LineSeries();

        // Act
        var result = SeriesColorResolver.ResolveSeriesColor(_testModel, series, null!);

        // Assert
        Assert.Equal(_testModel.Theme.PrimarySeriesColor, result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ResolveSeriesColorWithEmptyOrInvalidPaletteReturnsPrimaryColor(int paletteSize)
    {
        // Arrange
        var series = new LineSeries();
        var palette = paletteSize < 0 ? null! : new ColorRgba[paletteSize];

        // Act
        var result = SeriesColorResolver.ResolveSeriesColor(_testModel, series, palette);

        // Assert
        Assert.Equal(_testModel.Theme.PrimarySeriesColor, result);
    }

    [Theory]
    [InlineData(0, 0)] // First series gets first color
    [InlineData(1, 1)] // Second series gets second color
    [InlineData(2, 2)] // Third series gets third color
    public void ResolveSeriesColorWithMultipleSeriesReturnsCorrectSequentialColor(int seriesIndex, int expectedColorIndex)
    {
        // Arrange
        var series = CreateMultipleSeries();
        _testModel.Series.Clear();
        for (var i = 0; i <= seriesIndex; i++)
        {
            _testModel.AddSeries(series[i]);
        }

        // Act
        var result = SeriesColorResolver.ResolveSeriesColor(_testModel, series[seriesIndex], _testPalette);

        // Assert
        Assert.Equal(_testPalette[expectedColorIndex], result);
    }

    private LineSeries[] CreateMultipleSeries()
    {
        return new[]
        {
            new LineSeries(new[] { new PointD(1, 1) }),
            new LineSeries(new[] { new PointD(2, 2) }),
            new LineSeries(new[] { new PointD(3, 3) })
        };
    }

    [Fact]
    public void ResolveSeriesColorWithPaletteIndexUsesSpecifiedIndex()
    {
        // Arrange
        var model = new ChartModel();
        var series = new LineSeries(new[] { new PointD(1, 1) })
        {
            PaletteIndex = 2 // Explicitly set to third color
        };

        model.AddSeries(series);

        // Act
        var result = SeriesColorResolver.ResolveSeriesColor(model, series, _testPalette);

        // Assert
        Assert.Equal(_testPalette[2], result); // Should use third color (blue)
    }

    [Fact]
    public void ResolveSeriesColorWithScatterSeriesReturnsCorrectColor()
    {
        // Arrange
        var model = new ChartModel();
        var series = new ScatterSeries(new[] { new PointD(1, 1) });
        model.AddSeries(series);

        var palette = new[]
        {
            new ColorRgba(255, 0, 0), // Red
            new ColorRgba(0, 255, 0)  // Green
        };

        // Act
        var result = SeriesColorResolver.ResolveSeriesColor(model, series, palette);

        // Assert
        Assert.Equal(palette[0], result); // Should get first color
    }

    [Fact]
    public void ResolveSeriesColorWithIndexOutOfRangeWrapsAroundPalette()
    {
        // Arrange
        var model = new ChartModel();
        var series = new LineSeries(new[] { new PointD(1, 1) })
        {
            PaletteIndex = 10 // Index beyond palette size wraps via modulo
        };

        var palette = new[]
        {
            new ColorRgba(255, 0, 0), // Red
            new ColorRgba(0, 255, 0)  // Green
        };

        // Act
        var result = SeriesColorResolver.ResolveSeriesColor(model, series, palette);

        // Assert
        Assert.Equal(palette[10 % palette.Length], result);
    }

    [Fact]
    public void ResolveSeriesColorWithUnknownSeriesTypeReturnsPrimaryColor()
    {
        // Arrange
        var model = new ChartModel();
        var unknownObject = new object();
        var palette = new[]
        {
            new ColorRgba(255, 0, 0), // Red
            new ColorRgba(0, 255, 0)  // Green
        };

        // Act
        var result = SeriesColorResolver.ResolveSeriesColor(model, unknownObject, palette);

        // Assert
        Assert.Equal(model.Theme.PrimarySeriesColor, result);
    }

    [Fact]
    public void ResolveSeriesColorIsNotShiftedByHiddenSeries()
    {
        // Arrange
        var model = new ChartModel();
        var first = new LineSeries(new[] { new PointD(1, 1) });
        var second = new LineSeries(new[] { new PointD(2, 2) });
        model.AddSeries(first);
        model.AddSeries(second);

        // Act: toggling the first series off (legend click) must not recolor the second
        first.IsVisible = false;
        var result = SeriesColorResolver.ResolveSeriesColor(model, second, _testPalette);

        // Assert
        Assert.Equal(_testPalette[1], result);
    }

    [Fact]
    public void ResolveSeriesColorUsesOneSequencePerRenderingLayer()
    {
        // Arrange: a line and an area are drawn by different layers, each from palette[0]
        var model = new ChartModel();
        var line = new LineSeries(new[] { new PointD(1, 1) });
        var area = new AreaSeries(new[] { new PointD(1, 1) });
        model.AddSeries(line);
        model.AddSeries(area);

        // Act
        var lineColor = SeriesColorResolver.ResolveSeriesColor(model, line, _testPalette);
        var areaColor = SeriesColorResolver.ResolveSeriesColor(model, area, _testPalette);

        // Assert
        Assert.Equal(_testPalette[0], lineColor);
        Assert.Equal(_testPalette[0], areaColor);
    }
}
