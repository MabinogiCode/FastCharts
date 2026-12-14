using BenchmarkDotNet.Attributes;

using FastCharts.Core;
using FastCharts.Core.Series;
using FastCharts.Rendering.Skia;

using SkiaSharp;

namespace FastCharts.Benchmarks
{
    /// <summary>
    /// Cost of rendering a heatmap frame: with the cached grid image (pan/zoom, repaint) versus
    /// after the values changed (image rebuilt).
    /// </summary>
    [MemoryDiagnoser]
    public class HeatmapRenderBenchmarks
    {
        private readonly SkiaChartRenderer _renderer = new SkiaChartRenderer();
        private ChartModel _model = new ChartModel();
        private HeatmapSeries _series = new HeatmapSeries(new[] { 0.0 }, 1, 1, 0, 1, 0, 1);
        private double[] _values = System.Array.Empty<double>();
        private SKBitmap _bitmap = new SKBitmap(1, 1);
        private SKCanvas _canvas = new SKCanvas(new SKBitmap(1, 1));

        [Params(100, 1000)]
        public int GridSize { get; set; }

        [GlobalSetup]
        public void Setup()
        {
            _values = new double[GridSize * GridSize];
            for (var i = 0; i < _values.Length; i++)
            {
                _values[i] = i % 97;
            }

            _model = new ChartModel();
            _series = _model.AddHeatmap(_values, GridSize, GridSize, 0, 1, 0, 1);
            _bitmap = new SKBitmap(1200, 800);
            _canvas = new SKCanvas(_bitmap);
            _renderer.Render(_model, _canvas, 1200, 800);
        }

        [GlobalCleanup]
        public void Cleanup()
        {
            _canvas.Dispose();
            _bitmap.Dispose();
            _renderer.Dispose();
        }

        [Benchmark(Baseline = true)]
        public void RenderCachedImage()
        {
            _renderer.Render(_model, _canvas, 1200, 800);
        }

        [Benchmark]
        public void RenderAfterValuesChanged()
        {
            _series.SetValues(_values);
            _renderer.Render(_model, _canvas, 1200, 800);
        }
    }
}
