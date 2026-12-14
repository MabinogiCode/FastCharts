using FastCharts.Core;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using FastCharts.Tests.Helpers;
using SkiaSharp;
using System;
using System.Linq;
using Xunit;

namespace FastCharts.Tests;

public class ChartRenderTestHelperTests
{
    [Fact]
    public void RenderShouldReturnBitmapAndModelWithDefaultDimensions()
    {
        // Arrange
        var model = new ChartModel();

        // Act
        var (bitmap, returnedModel) = ChartRenderTestHelper.Render(model);

        // Assert
        Assert.NotNull(bitmap);
        Assert.Equal(420, bitmap.Width); // Default width
        Assert.Equal(300, bitmap.Height); // Default height
        Assert.Same(model, returnedModel);

        bitmap.Dispose();
    }

    [Theory]
    [InlineData(100, 50)]
    [InlineData(800, 600)]
    [InlineData(1920, 1080)]
    public void RenderShouldReturnBitmapWithSpecifiedDimensions(int width, int height)
    {
        // Arrange
        var model = new ChartModel();

        // Act
        var (bitmap, returnedModel) = ChartRenderTestHelper.Render(model, width, height);

        // Assert
        Assert.NotNull(bitmap);
        Assert.Equal(width, bitmap.Width);
        Assert.Equal(height, bitmap.Height);
        Assert.Same(model, returnedModel);

        bitmap.Dispose();
    }

    [Fact]
    public void RenderShouldProduceValidBitmapWithChartContent()
    {
        // Arrange
        var model = new ChartModel();
        var points = new[]
        {
            new PointD(0, 0),
            new PointD(1, 1),
            new PointD(2, 0)
        };
        model.AddSeries(new LineSeries(points));

        // Act
        var (bitmap, _) = ChartRenderTestHelper.Render(model);

        // Assert
        Assert.NotNull(bitmap);

        // Verify bitmap contains some non-transparent pixels (indicating content was rendered)
        var hasContent = false;
        for (var y = 0; y < bitmap.Height && !hasContent; y++)
        {
            for (var x = 0; x < bitmap.Width && !hasContent; x++)
            {
                var pixel = bitmap.GetPixel(x, y);
                if (pixel.Alpha > 0)
                {
                    hasContent = true;
                }
            }
        }
        Assert.True(hasContent, "Rendered bitmap should contain visible content");

        bitmap.Dispose();
    }

    [Fact]
    public void CountDifferingPixelsShouldReturnZeroForIdenticalBitmaps()
    {
        // Arrange
        using var bitmap1 = new SKBitmap(10, 10);
        using var bitmap2 = new SKBitmap(10, 10);

        // Fill both with same color
        for (var y = 0; y < 10; y++)
        {
            for (var x = 0; x < 10; x++)
            {
                bitmap1.SetPixel(x, y, SKColors.Red);
                bitmap2.SetPixel(x, y, SKColors.Red);
            }
        }

        // Act
        var result = ChartRenderTestHelper.CountDifferingPixels(bitmap1, bitmap2);

        // Assert
        Assert.Equal(0, result);
    }

    [Fact]
    public void CountDifferingPixelsShouldReturnCorrectCountForDifferentBitmaps()
    {
        // Arrange
        using var bitmap1 = new SKBitmap(10, 10);
        using var bitmap2 = new SKBitmap(10, 10);

        // Fill bitmap1 with red, bitmap2 with blue
        for (var y = 0; y < 10; y++)
        {
            for (var x = 0; x < 10; x++)
            {
                bitmap1.SetPixel(x, y, SKColors.Red);
                bitmap2.SetPixel(x, y, SKColors.Blue);
            }
        }

        // Act
        var result = ChartRenderTestHelper.CountDifferingPixels(bitmap1, bitmap2);

        // Assert
        Assert.Equal(100, result); // All 100 pixels differ (10x10)
    }

    [Fact]
    public void CountDifferingPixelsShouldHandleDifferentSizedBitmaps()
    {
        // Arrange
        using var bitmap1 = new SKBitmap(10, 10); // 100 pixels
        using var bitmap2 = new SKBitmap(5, 8);   // 40 pixels

        // Fill with different colors
        for (var y = 0; y < bitmap1.Height; y++)
        {
            for (var x = 0; x < bitmap1.Width; x++)
            {
                bitmap1.SetPixel(x, y, SKColors.Red);
            }
        }

        for (var y = 0; y < bitmap2.Height; y++)
        {
            for (var x = 0; x < bitmap2.Width; x++)
            {
                bitmap2.SetPixel(x, y, SKColors.Blue);
            }
        }

        // Act
        var result = ChartRenderTestHelper.CountDifferingPixels(bitmap1, bitmap2);

        // Assert
        Assert.Equal(40, result); // Should compare only the overlapping area (5x8 = 40)
    }

    [Fact]
    public void CountDifferingPixelsShouldCountPartialDifferences()
    {
        // Arrange
        using var bitmap1 = new SKBitmap(10, 10);
        using var bitmap2 = new SKBitmap(10, 10);

        // Fill both with red initially
        for (var y = 0; y < 10; y++)
        {
            for (var x = 0; x < 10; x++)
            {
                bitmap1.SetPixel(x, y, SKColors.Red);
                bitmap2.SetPixel(x, y, SKColors.Red);
            }
        }

        // Change a few pixels in bitmap2
        bitmap2.SetPixel(0, 0, SKColors.Blue);
        bitmap2.SetPixel(5, 5, SKColors.Green);
        bitmap2.SetPixel(9, 9, SKColors.Yellow);

        // Act
        var result = ChartRenderTestHelper.CountDifferingPixels(bitmap1, bitmap2);

        // Assert
        Assert.Equal(3, result); // Only 3 pixels differ
    }

    [Fact]
    public void SetVisibleRangeShouldSetBothAxesCorrectly()
    {
        // Arrange
        var model = new ChartModel();

        // Act
        ChartRenderTestHelper.SetVisibleRange(model, 10.0, 20.0, 30.0, 40.0);

        // Assert
        Assert.Equal(10.0, model.XAxis.VisibleRange.Min);
        Assert.Equal(20.0, model.XAxis.VisibleRange.Max);
        Assert.Equal(30.0, model.YAxis.VisibleRange.Min);
        Assert.Equal(40.0, model.YAxis.VisibleRange.Max);
    }

    [Fact]
    public void SetVisibleRangeShouldHandleNegativeValues()
    {
        // Arrange
        var model = new ChartModel();

        // Act
        ChartRenderTestHelper.SetVisibleRange(model, -100.0, -50.0, -25.0, 75.0);

        // Assert
        Assert.Equal(-100.0, model.XAxis.VisibleRange.Min);
        Assert.Equal(-50.0, model.XAxis.VisibleRange.Max);
        Assert.Equal(-25.0, model.YAxis.VisibleRange.Min);
        Assert.Equal(75.0, model.YAxis.VisibleRange.Max);
    }

    [Fact]
    public void SetVisibleRangeShouldHandleZeroAndDecimalValues()
    {
        // Arrange
        var model = new ChartModel();

        // Act
        ChartRenderTestHelper.SetVisibleRange(model, 0.0, 1.5, -0.5, 2.75);

        // Assert
        Assert.Equal(0.0, model.XAxis.VisibleRange.Min);
        Assert.Equal(1.5, model.XAxis.VisibleRange.Max);
        Assert.Equal(-0.5, model.YAxis.VisibleRange.Min);
        Assert.Equal(2.75, model.YAxis.VisibleRange.Max);
    }

    [Fact]
    public void IntegrationTestRenderAndCompareShouldProduceDifferentResults()
    {
        // Arrange
        var emptyModel = new ChartModel();
        ChartRenderTestHelper.SetVisibleRange(emptyModel, 0, 10, 0, 10);

        var modelWithData = new ChartModel();
        ChartRenderTestHelper.SetVisibleRange(modelWithData, 0, 10, 0, 10);
        var points = Enumerable.Range(0, 10)
            .Select(i => new PointD(i, Math.Sin(i * 0.5) * 5 + 5))
            .ToArray();
        modelWithData.AddSeries(new LineSeries(points));

        // Act
        var (emptyBitmap, _) = ChartRenderTestHelper.Render(emptyModel);
        var (dataBitmap, _) = ChartRenderTestHelper.Render(modelWithData);
        var differences = ChartRenderTestHelper.CountDifferingPixels(emptyBitmap, dataBitmap);

        // Assert
        Assert.True(differences > 0, "Charts with and without data should render differently");

        emptyBitmap.Dispose();
        dataBitmap.Dispose();
    }

    [Fact]
    public void RenderShouldNotThrowWithComplexChartModel()
    {
        // Arrange
        var model = new ChartModel();
        model.AddSeries(new LineSeries(new[] { new PointD(0, 0), new PointD(10, 10) }));
        model.AddSeries(new ScatterSeries(new[] { new PointD(5, 5), new PointD(7, 3) }) { MarkerSize = 8 });
        ChartRenderTestHelper.SetVisibleRange(model, -1, 11, -1, 11);

        // Act & Assert
        var renderAction = () => ChartRenderTestHelper.Render(model, 200, 150);
        Assert.Null(Record.Exception(() => _ = renderAction()));

        var (bitmap, _) = renderAction.Invoke();
        Assert.NotNull(bitmap);
        bitmap.Dispose();
    }
}