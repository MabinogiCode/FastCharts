using System;
using BenchmarkDotNet.Attributes;
using FastCharts.Core;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using FastCharts.Rendering.Skia;
using SkiaSharp;

namespace FastCharts.Benchmarks
{
    /// <summary>
    /// End-to-end Skia frame render cost (1200x800) across high-volume series types
    /// (Line, Scatter, OHLC, Bar) from 10K up to 1M points.
    /// </summary>
    [MemoryDiagnoser]
    public class LargeVolumeRenderBenchmarks
    {
        private readonly SkiaChartRenderer _renderer = new SkiaChartRenderer();
        private ChartModel _lineModel = new ChartModel();
        private ChartModel _scatterModel = new ChartModel();
        private ChartModel _ohlcModel = new ChartModel();
        private ChartModel _barModel = new ChartModel();
        private SKBitmap _bitmap = new SKBitmap(1, 1);
        private SKCanvas _canvas = new SKCanvas(new SKBitmap(1, 1));
        private double _panToggle;

        [Params(10_000, 100_000, 1_000_000)]
        public int PointCount { get; set; }

        [GlobalSetup]
        public void Setup()
        {
            var linePoints = new PointD[PointCount];
            var scatterPoints = new PointD[PointCount];
            var ohlcPoints = new OhlcPoint[PointCount];
            var barPoints = new BarPoint[PointCount];

            for (var i = 0; i < PointCount; i++)
            {
                var v = 50.0 + (Math.Sin(i * 0.005) * 30.0) + (Math.Cos(i * 0.017) * 10.0);
                linePoints[i] = new PointD(i, v);
                scatterPoints[i] = new PointD(i, v);
                ohlcPoints[i] = new OhlcPoint(i, v, v + 4.0, v - 4.0, v + ((i & 1) == 0 ? 2.0 : -2.0), 100.0 + (i % 50));
                barPoints[i] = new BarPoint(i, v);
            }

            _lineModel = new ChartModel();
            _lineModel.AddSeries(new LineSeries(linePoints));
            _lineModel.AutoFitDataRange();

            _scatterModel = new ChartModel();
            _scatterModel.AddSeries(new ScatterSeries(scatterPoints) { MarkerSize = 3 });
            _scatterModel.AutoFitDataRange();

            _ohlcModel = new ChartModel();
            _ohlcModel.AddSeries(new OhlcSeries(ohlcPoints) { ShowVolume = true });
            _ohlcModel.AutoFitDataRange();

            _barModel = new ChartModel();
            _barModel.AddSeries(new BarSeries(barPoints));
            _barModel.AutoFitDataRange();

            _bitmap = new SKBitmap(1200, 800);
            _canvas = new SKCanvas(_bitmap);

            // Warm line geometry cache for cached repaint benchmark
            _renderer.Render(_lineModel, _canvas, 1200, 800);
        }

        [GlobalCleanup]
        public void Cleanup()
        {
            _canvas.Dispose();
            _bitmap.Dispose();
            _renderer.Dispose();
            _lineModel.Dispose();
            _scatterModel.Dispose();
            _ohlcModel.Dispose();
            _barModel.Dispose();
        }

        [Benchmark(Description = "Line (cached repaint)")]
        public void RenderLineCached()
        {
            _renderer.Render(_lineModel, _canvas, 1200, 800);
        }

        [Benchmark(Description = "Line (pan/LTTB rebuild)")]
        public void RenderLinePanRebuild()
        {
            _panToggle = _panToggle == 0 ? 1.0 : 0.0;
            _lineModel.XAxis.VisibleRange = new FRange(_panToggle, PointCount - 1 + _panToggle);
            _renderer.Render(_lineModel, _canvas, 1200, 800);
        }

        [Benchmark(Description = "Scatter (pixel-raster LOD)")]
        public void RenderScatter()
        {
            _renderer.Render(_scatterModel, _canvas, 1200, 800);
        }

        [Benchmark(Description = "OHLC + Volume (pixel-bucket LOD)")]
        public void RenderOhlc()
        {
            _renderer.Render(_ohlcModel, _canvas, 1200, 800);
        }

        [Benchmark(Description = "Bar (pixel-bucket LOD)")]
        public void RenderBar()
        {
            _renderer.Render(_barModel, _canvas, 1200, 800);
        }
    }
}
