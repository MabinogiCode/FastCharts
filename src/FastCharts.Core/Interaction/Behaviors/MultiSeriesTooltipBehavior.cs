#pragma warning disable S3267
using FastCharts.Core.Axes;
using FastCharts.Core.Helpers;
using FastCharts.Core.Series;
using System;
using System.Globalization;
using System.Linq;
using System.Diagnostics.CodeAnalysis;

namespace FastCharts.Core.Interaction.Behaviors;

/// <summary>
/// Builds a tooltip listing the value of every visible series near the pointer X position; a click locks it in place.
/// </summary>
[SuppressMessage("Performance", "S3267", Justification = "Algorithmic loops replaced by LINQ per analyzer rule.")]
public sealed class MultiSeriesTooltipBehavior : IBehavior
{
    /// <summary>
    /// Gets or sets the X distance, as a fraction of the visible X range, within which a point counts as being at the pointer position.
    /// </summary>
    public double XSnapToleranceFraction { get; set; } = 0.01;
    /// <summary>
    /// Gets or sets the maximum number of series listed in the tooltip.
    /// </summary>
    public int MaxSeries { get; set; } = 32;
    /// <summary>
    /// Gets or sets the format of one series line (placeholders: series title, Y value).
    /// </summary>
    public string LineFormat { get; set; } = "{0}: {1}";
    /// <summary>
    /// Gets or sets the format of the header line (placeholder: X value).
    /// </summary>
    public string HeaderFormat { get; set; } = "X = {0}";
    /// <summary>
    /// Gets or sets the numeric format string applied to Y values.
    /// </summary>
    public string NumberFormatY { get; set; } = "G";
    /// <summary>
    /// Gets or sets the numeric format string applied to X values.
    /// </summary>
    public string NumberFormatX { get; set; } = "G";

    /// <summary>
    /// Maximum pointer travel (in pixels) between press and release for a left click to toggle
    /// the tooltip lock. Longer travels are drags (pan) and leave the lock untouched.
    /// </summary>
    public double ClickTolerance { get; set; } = 4;

    private bool _clickPending;
    private double _pressX;
    private double _pressY;

    /// <inheritdoc />
    public bool OnEvent(ChartModel model, InteractionEvent ev)
    {
        if (ev.Handled)
        {
            return false;
        }

        model.InteractionState ??= new InteractionState();
        var st = model.InteractionState;
        if (ev.Type == PointerEventType.Down && ev.Button == PointerButton.Left)
        {
            // The lock toggles on release, once we know the press was a click and not a pan
            // drag (left drag) or a zoom rectangle (Shift + left drag).
            _clickPending = !ev.Modifiers.Shift;
            _pressX = ev.PixelX;
            _pressY = ev.PixelY;
            return false;
        }
        else if (ev.Type == PointerEventType.Up && ev.Button == PointerButton.Left)
        {
            var isClick = _clickPending && !MovedBeyondTolerance(ev);
            _clickPending = false;
            if (!isClick)
            {
                return false;
            }

            st.TooltipLocked = !st.TooltipLocked;
            if (!st.TooltipLocked)
            {
                st.TooltipAnchorX = null;
            }
            return true;
        }
        else if (ev.Type == PointerEventType.Leave)
        {
            _clickPending = false;
            if (!st.TooltipLocked)
            {
                st.TooltipText = null;
                st.TooltipSeries.Clear();
            }
            return false;
        }
        else if (ev.Type == PointerEventType.Move)
        {
            if (_clickPending && MovedBeyondTolerance(ev))
            {
                _clickPending = false; // became a drag
            }
            if (st.TooltipLocked || !st.DataX.HasValue)
            {
                return false;
            }
            Build(model, st, st.DataX.Value);
            return true;
        }
        return false;
    }

    private bool MovedBeyondTolerance(InteractionEvent ev)
    {
        var dx = ev.PixelX - _pressX;
        var dy = ev.PixelY - _pressY;
        return (dx * dx) + (dy * dy) > ClickTolerance * ClickTolerance;
    }

    private void Build(ChartModel model, InteractionState st, double x)
    {
        var xAxis = model.XAxis;
        var xr = xAxis.VisibleRange;
        double minX;
        double maxX;
        if (AxisCoordinates.IsLinear(xAxis))
        {
            var tol = xr.Size * XSnapToleranceFraction;
            minX = x - tol;
            maxX = x + tol;
        }
        else
        {
            var t = AxisCoordinates.ToNormalized(xAxis, xr, x);
            var lo = AxisCoordinates.FromNormalized(xAxis, xr, t - XSnapToleranceFraction);
            var hi = AxisCoordinates.FromNormalized(xAxis, xr, t + XSnapToleranceFraction);
            minX = Math.Min(lo, hi);
            maxX = Math.Max(lo, hi);
        }

        var ci = CultureInfo.InvariantCulture;
        st.TooltipSeries.Clear();
        if (st.TooltipSeries.Capacity < MaxSeries)
        {
            st.TooltipSeries.Capacity = MaxSeries;
        }

        void AddPoint(SeriesBase seriesRef, string? title, double px, double py, int? paletteIndex)
        {
            if (st.TooltipSeries.Count < MaxSeries)
            {
                st.TooltipSeries.Add(new TooltipSeriesValue { Title = title ?? "?", X = px, Y = py, PaletteIndex = paletteIndex, SeriesReference = seriesRef });
            }
        }

        foreach (var s in model.Series)
        {
            if (st.TooltipSeries.Count >= MaxSeries)
            {
                break;
            }
            if (!s.IsVisible || s.IsEmpty)
            {
                continue;
            }

            // Series may be fed from another thread: read them under their lock
            lock (s.SyncRoot)
            {
                AddSeriesValues(st, s, x, minX, maxX, AddPoint);
            }
        }

        if (st.TooltipSeries.Count == 0)
        {
            st.TooltipText = null;
            return;
        }

        var anchorX = st.TooltipSeries[0].X;
        st.TooltipAnchorX = anchorX;
        var formattedX = xAxis is DateTimeAxis or CategoryAxis
            ? ((AxisBase)xAxis).FormatValue(anchorX) ?? anchorX.ToString(NumberFormatX, ci)
            : anchorX.ToString(NumberFormatX, ci);
        var header = string.Format(ci, HeaderFormat, formattedX);
        var sb = new System.Text.StringBuilder(header.Length + (st.TooltipSeries.Count * 24));
        sb.Append(header);
        for (var i = 0; i < st.TooltipSeries.Count; i++)
        {
            var v = st.TooltipSeries[i];
            var val = v.Y.ToString(NumberFormatY, ci);
            sb.Append('\n');
            sb.AppendFormat(ci, LineFormat, v.Title ?? "?", val);
        }
        st.TooltipText = sb.ToString();
    }

    private void AddSeriesValues(InteractionState st, SeriesBase s, double x, double minX, double maxX, Action<SeriesBase, string?, double, double, int?> addPoint)
    {
        switch (s)
        {
            case LineSeries ls:
                {
                    var start = 0;
                    var end = ls.Data.Count;
                    if (ls.TryGetIndexRange(minX, maxX, out var first, out var last))
                    {
                        start = first;
                        end = last;
                    }
                    AddClosest(st, ls, ls.Data, start, end, x, minX, maxX, ls.Title, ls.PaletteIndex);
                    break;
                }
            case ScatterSeries sc:
                { AddClosest(st, sc, sc.Data, 0, sc.Data.Count, x, minX, maxX, sc.Title, sc.PaletteIndex); break; }
            case BarSeries bar:
                {
                    var halfW = bar.GetWidthFor(0) * 0.5;
                    for (var i = 0; i < bar.Data.Count; i++)
                    {
                        var p = bar.Data[i];
                        if (Math.Abs(p.X - x) <= halfW)
                        {
                            addPoint(bar, bar.Title ?? "Bar", p.X, p.Y, bar.PaletteIndex);
                        }
                    }
                    break;
                }
            case StackedBarSeries sbar:
                {
                    var halfW = sbar.GetWidthFor(0) * 0.5;
                    for (var i = 0; i < sbar.Data.Count; i++)
                    {
                        var p = sbar.Data[i];
                        if (Math.Abs(p.X - x) <= halfW && p.Values != null)
                        {
                            var total = 0.0;
                            for (var v = 0; v < p.Values.Length; v++)
                            {
                                total += p.Values[v];
                            }

                            addPoint(sbar, sbar.Title ?? "Stack", p.X, total, sbar.PaletteIndex);
                        }
                    }
                    break;
                }
            case OhlcSeries ohlc:
                {
                    for (var i = 0; i < ohlc.Data.Count; i++)
                    {
                        var p = ohlc.Data[i];
                        if (p.X >= minX && p.X <= maxX)
                        {
                            addPoint(ohlc, ohlc.Title ?? "OHLC", p.X, p.Close, ohlc.PaletteIndex);
                        }
                    }
                    break;
                }
            case ErrorBarSeries err:
                {
                    for (var i = 0; i < err.Data.Count; i++)
                    {
                        var p = err.Data[i];
                        if (p.X >= minX && p.X <= maxX)
                        {
                            addPoint(err, err.Title ?? "Err", p.X, p.Y, err.PaletteIndex);
                        }
                    }
                    break;
                }
            default:
                { break; }
        }
    }

    /// <summary>
    /// Adds up to the 3 points of data[start..end) closest to <paramref name="x"/> (within
    /// [<paramref name="minX"/>, <paramref name="maxX"/>]), nearest first — single pass, zero array allocations.
    /// </summary>
    private void AddClosest(InteractionState st, SeriesBase seriesRef, System.Collections.Generic.IList<FastCharts.Core.Primitives.PointD> data, int start, int end, double x, double minX, double maxX, string? title, int? paletteIndex)
    {
        var i0 = -1;
        var i1 = -1;
        var i2 = -1;
        var d0 = double.PositiveInfinity;
        var d1 = double.PositiveInfinity;
        var d2 = double.PositiveInfinity;

        for (var i = start; i < end; i++)
        {
            var px = data[i].X;
            if (px < minX || px > maxX || double.IsNaN(px))
            {
                continue;
            }

            var d = Math.Abs(px - x);
            if (double.IsNaN(d))
            {
                continue;
            }

            if (d < d0)
            {
                d2 = d1; i2 = i1;
                d1 = d0; i1 = i0;
                d0 = d; i0 = i;
            }
            else if (d < d1)
            {
                d2 = d1; i2 = i1;
                d1 = d; i1 = i;
            }
            else if (d < d2)
            {
                d2 = d; i2 = i;
            }
        }

        var resolvedTitle = title ?? "Line";
        if (i0 >= 0 && st.TooltipSeries.Count < MaxSeries)
        {
            var p = data[i0];
            st.TooltipSeries.Add(new TooltipSeriesValue { Title = resolvedTitle, X = p.X, Y = p.Y, PaletteIndex = paletteIndex, SeriesReference = seriesRef });
        }

        if (i1 >= 0 && st.TooltipSeries.Count < MaxSeries)
        {
            var p = data[i1];
            st.TooltipSeries.Add(new TooltipSeriesValue { Title = resolvedTitle, X = p.X, Y = p.Y, PaletteIndex = paletteIndex, SeriesReference = seriesRef });
        }

        if (i2 >= 0 && st.TooltipSeries.Count < MaxSeries)
        {
            var p = data[i2];
            st.TooltipSeries.Add(new TooltipSeriesValue { Title = resolvedTitle, X = p.X, Y = p.Y, PaletteIndex = paletteIndex, SeriesReference = seriesRef });
        }
    }
}
#pragma warning restore S3267
