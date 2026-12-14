using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using FastCharts.Core;

namespace FastCharts.Rendering.Skia.Extensions;

/// <summary>
/// Cross-platform extension methods for exporting <see cref="ChartModel"/> charts to PNG and SVG using Skia.
/// Works across WPF, Avalonia, WinUI, MAUI and headless server environments.
/// </summary>
public static class ChartExportExtensions
{
    /// <summary>
    /// Exports the chart to a PNG file.
    /// </summary>
    public static void ExportToPng(this ChartModel model, string filePath, int width, int height, int quality = 100, bool transparentBackground = false)
    {
        ValidateFileExport(model, filePath, width, height);

        using var renderer = new SkiaChartRenderer();
        using var stream = File.Create(filePath);
        renderer.ExportPng(model, stream, width, height, quality, transparentBackground);
    }

    /// <summary>
    /// Exports the chart to a PNG file asynchronously.
    /// </summary>
    public static async Task ExportToPngAsync(this ChartModel model, string filePath, int width, int height, int quality = 100, bool transparentBackground = false, CancellationToken cancellationToken = default)
    {
        ValidateFileExport(model, filePath, width, height);

        using var renderer = new SkiaChartRenderer();
        using var stream = File.Create(filePath);
        await renderer.ExportPngAsync(model, stream, width, height, quality, transparentBackground, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Exports the chart to PNG format into a writable stream.
    /// </summary>
    public static void ExportToPng(this ChartModel model, Stream destination, int width, int height, int quality = 100, bool transparentBackground = false)
    {
        ValidateStreamExport(model, destination, width, height);

        using var renderer = new SkiaChartRenderer();
        renderer.ExportPng(model, destination, width, height, quality, transparentBackground);
    }

    /// <summary>
    /// Exports the chart to a scalable SVG file.
    /// </summary>
    public static void ExportToSvg(this ChartModel model, string filePath, int width, int height)
    {
        ValidateFileExport(model, filePath, width, height);

        using var renderer = new SkiaChartRenderer();
        using var stream = File.Create(filePath);
        renderer.ExportSvg(model, stream, width, height);
    }

    /// <summary>
    /// Exports the chart to a scalable SVG document into a writable stream.
    /// </summary>
    public static void ExportToSvg(this ChartModel model, Stream destination, int width, int height)
    {
        ValidateStreamExport(model, destination, width, height);

        using var renderer = new SkiaChartRenderer();
        renderer.ExportSvg(model, destination, width, height);
    }

    private static void ValidateFileExport(ChartModel model, string filePath, int width, int height)
    {
        if (model == null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("File path cannot be null or empty", nameof(filePath));
        }

        if (width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Width must be positive");
        }

        if (height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height), "Height must be positive");
        }
    }

    private static void ValidateStreamExport(ChartModel model, Stream destination, int width, int height)
    {
        if (model == null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        if (destination == null)
        {
            throw new ArgumentNullException(nameof(destination));
        }

        if (width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Width must be positive");
        }

        if (height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height), "Height must be positive");
        }
    }
}
