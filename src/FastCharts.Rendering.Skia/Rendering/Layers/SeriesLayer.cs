using System;
using System.Collections.Generic;
using FastCharts.Core.Series;

namespace FastCharts.Rendering.Skia.Rendering.Layers;

internal sealed class SeriesLayer : IRenderLayer, IDisposable
{
    private readonly HeatmapLayer _heatmap = new();
    private readonly AreaBandLayer _areaBand = new();
    private readonly BarLayer _bar = new();
    private readonly StackedBarLayer _stackedBar = new();
    private readonly OhlcLayer _ohlc = new();
    private readonly ErrorBarLayer _errorBar = new();
    private readonly ScatterLayer _scatter = new();
    private readonly StepLineLayer _stepLine = new();
    private readonly LineLayer _line = new();

    private readonly ISeriesSubLayer[] _defaultOrder;
    private readonly Dictionary<Type, Action<SkiaRenderContext, SeriesBase>> _customRenderers = new();
    private readonly List<(SeriesBase Series, int DefaultOrder, int Index)> _orderedBuffer = new();

    public SeriesLayer()
    {
        _defaultOrder = new ISeriesSubLayer[]
        {
            _heatmap,
            _areaBand,
            _bar,
            _stackedBar,
            _ohlc,
            _errorBar,
            _scatter,
            _stepLine,
            _line
        };
    }

    public void RegisterCustomRenderer<TSeries>(Action<SkiaRenderContext, TSeries> renderer)
        where TSeries : SeriesBase
    {
        if (renderer == null)
        {
            throw new ArgumentNullException(nameof(renderer));
        }

        _customRenderers[typeof(TSeries)] = (ctx, s) => renderer(ctx, (TSeries)s);
    }

    public void Render(RenderContext ctx)
    {
        var seriesList = ctx.Model.Series;
        var needsCustomOrdering = _customRenderers.Count > 0;
        if (!needsCustomOrdering)
        {
            for (var i = 0; i < seriesList.Count; i++)
            {
                if (seriesList[i].ZIndex != 0)
                {
                    needsCustomOrdering = true;
                    break;
                }
            }
        }

        if (!needsCustomOrdering)
        {
            for (var i = 0; i < _defaultOrder.Length; i++)
            {
                _defaultOrder[i].Render(ctx);
            }

            return;
        }

        RenderOrderedByZIndex(ctx);
    }

    public void ClearCaches()
    {
        _line.ClearCache();
        _heatmap.ClearCache();
        _scatter.ClearCache();
        _ohlc.ClearCache();
        _bar.ClearCache();
    }

    public void Dispose()
    {
        _line.Dispose();
        _heatmap.Dispose();
        _scatter.Dispose();
        _ohlc.ClearCache();
        _bar.ClearCache();
    }

    private void RenderOrderedByZIndex(RenderContext ctx)
    {
        var seriesList = ctx.Model.Series;
        _orderedBuffer.Clear();
        for (var i = 0; i < seriesList.Count; i++)
        {
            var s = seriesList[i];
            if (s != null && s.IsVisible)
            {
                _orderedBuffer.Add((s, GetDefaultOrder(s), i));
            }
        }

        _orderedBuffer.Sort((a, b) =>
        {
            var zCmp = a.Series.ZIndex.CompareTo(b.Series.ZIndex);
            if (zCmp != 0)
            {
                return zCmp;
            }

            var ordCmp = a.DefaultOrder.CompareTo(b.DefaultOrder);
            return ordCmp != 0 ? ordCmp : a.Index.CompareTo(b.Index);
        });

        SkiaRenderContext? publicCtx = null;
        for (var i = 0; i < _orderedBuffer.Count; i++)
        {
            var s = _orderedBuffer[i].Series;
            if (_customRenderers.TryGetValue(s.GetType(), out var custom))
            {
                publicCtx ??= new SkiaRenderContext(ctx);
                ctx.Canvas.Save();
                ctx.Canvas.ClipRect(ctx.PlotRect);
                custom(publicCtx, s);
                ctx.Canvas.Restore();
                continue;
            }

            RenderBuiltInSeries(ctx, s);
        }

        _line.SweepUnseen();
        _heatmap.SweepUnseen();
    }

    private void RenderBuiltInSeries(RenderContext ctx, SeriesBase s)
    {
        switch (s)
        {
            case HeatmapSeries hs:
                _heatmap.RenderSingle(ctx, hs, fitRange: true);
                break;
            case AreaSeries area:
                AreaBandLayer.RenderArea(ctx, area);
                break;
            case BandSeries band:
                AreaBandLayer.RenderBand(ctx, band);
                break;
            case BarSeries bar:
                _bar.RenderSingle(ctx, bar);
                break;
            case StackedBarSeries sbar:
                StackedBarLayer.RenderSingle(ctx, sbar);
                break;
            case OhlcSeries ohlc:
                _ohlc.RenderSingle(ctx, ohlc);
                break;
            case ErrorBarSeries err:
                ErrorBarLayer.RenderSingle(ctx, err);
                break;
            case ScatterSeries sc:
                _scatter.RenderSingle(ctx, sc);
                break;
            case StepLineSeries sls:
                StepLineLayer.RenderSingle(ctx, sls);
                break;
            case LineSeries ls:
                _line.RenderSingle(ctx, ls);
                break;
            default:
                break;
        }
    }

    private static int GetDefaultOrder(SeriesBase s)
    {
        return s switch
        {
            HeatmapSeries => 0,
            AreaSeries => 1,
            BandSeries => 2,
            BarSeries => 3,
            StackedBarSeries => 4,
            OhlcSeries => 5,
            ErrorBarSeries => 6,
            ScatterSeries => 7,
            StepLineSeries => 8,
            LineSeries => 9,
            _ => 10
        };
    }
}
