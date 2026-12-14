using FastCharts.Core.Axes;
using FastCharts.Core.Helpers;
using FastCharts.Core.Utilities;

namespace FastCharts.Core.Interaction.Behaviors;

/// <summary>
/// Pans the visible window by dragging with the left button (without Shift).
/// </summary>
public sealed class PanBehavior : IBehavior
{
    private bool _dragging;
    private double _lastX;
    private double _lastY;

    /// <inheritdoc />
    public bool OnEvent(ChartModel model, InteractionEvent ev)
    {
        if (ev.Handled)
        {
            return false;
        }

        model.InteractionState ??= new InteractionState();
        var st = model.InteractionState;

        return ev.Type switch
        {
            PointerEventType.Down => HandleDown(st, ev),
            PointerEventType.Move => HandleMove(model, ev),
            PointerEventType.Up or PointerEventType.Leave => HandleUpOrLeave(st),
            PointerEventType.Wheel or
            PointerEventType.KeyDown or
            PointerEventType.None => false,
            _ => false
        };
    }

    private bool HandleDown(InteractionState st, InteractionEvent ev)
    {
        if (ev.Button == PointerButton.Left && !ev.Modifiers.Shift)
        {
            _dragging = true;
            _lastX = ev.PixelX;
            _lastY = ev.PixelY;
            st.IsPanning = true;
            return true;
        }
        return false;
    }

    private bool HandleMove(ChartModel model, InteractionEvent ev)
    {
        if (!_dragging)
        {
            return false;
        }

        var dxPx = ev.PixelX - _lastX;
        var dyPx = ev.PixelY - _lastY;

        var area = PlotLayout.Compute(model, ev.SurfaceWidth, ev.SurfaceHeight);
        var plotW = area.Width;
        var plotH = area.Height;

        // Shift in normalized axis space: identical to a data-space pan on linear axes,
        // and keeps a constant on-screen speed on logarithmic axes.
        var dxNorm = plotW > 0 ? -dxPx / plotW : 0.0;
        var dyNorm = plotH > 0 ? dyPx / plotH : 0.0;

        if (DoubleUtils.IsNotZero(dxNorm) || DoubleUtils.IsNotZero(dyNorm))
        {
            var newX = AxisCoordinates.SubRange(model.XAxis, model.XAxis.VisibleRange, dxNorm, 1 + dxNorm);
            var newY = AxisCoordinates.SubRange(model.YAxis, model.YAxis.VisibleRange, dyNorm, 1 + dyNorm);
            model.Viewport.SetVisible(newX, newY);
        }

        _lastX = ev.PixelX;
        _lastY = ev.PixelY;
        return true;
    }

    private bool HandleUpOrLeave(InteractionState st)
    {
        if (!_dragging)
        {
            return false;
        }

        _dragging = false;
        st.IsPanning = false;
        return true;
    }
}
