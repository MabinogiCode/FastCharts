using System.Globalization;
using FastCharts.Core.Axes;

namespace FastCharts.Core.Interaction.Behaviors;

/// <summary>
/// Shows a crosshair that follows the pointer and the data coordinates under it.
/// </summary>
public sealed class CrosshairBehavior : IBehavior
{
    /// <summary>
    /// Gets or sets the format string (one placeholder) for the X line of the crosshair tooltip.
    /// </summary>
    public string TooltipFormatX { get; set; } = "X: {0}";
    /// <summary>
    /// Gets or sets the format string (one placeholder) for the Y line of the crosshair tooltip.
    /// </summary>
    public string TooltipFormatY { get; set; } = "Y: {0}";

    /// <inheritdoc />
    public bool OnEvent(ChartModel model, InteractionEvent ev)
    {
        model.InteractionState ??= new InteractionState();
        var st = model.InteractionState;

        return ev.Type switch
        {
            PointerEventType.Move => HandleMove(model, st, ev),
            PointerEventType.Leave => HandleLeave(st),
            PointerEventType.Down or
            PointerEventType.Up or
            PointerEventType.Wheel or
            PointerEventType.KeyDown or
            PointerEventType.None => false,
            _ => false
        };
    }

    private bool HandleMove(ChartModel model, InteractionState st, InteractionEvent ev)
    {
        st.ShowCrosshair = true;
        st.PixelX = ev.PixelX;
        st.PixelY = ev.PixelY;

        if (!st.TooltipLocked && st.DataX.HasValue && st.DataY.HasValue)
        {
            var ci = CultureInfo.InvariantCulture;
            var xText = FormatAxisCoordinate(model.XAxis, st.DataX.Value, ci);
            var yText = FormatAxisCoordinate(model.YAxis, st.DataY.Value, ci);
            st.TooltipText = string.Format(ci, "{0}\n{1}",
                string.Format(ci, TooltipFormatX, xText),
                string.Format(ci, TooltipFormatY, yText));
        }

        return true;
    }

    private static bool HandleLeave(InteractionState st)
    {
        if (st.TooltipLocked)
        {
            return false;
        }

        st.ShowCrosshair = false;
        st.TooltipText = null;
        return true;
    }

    private static string FormatAxisCoordinate(Abstractions.IAxis<double> axis, double value, CultureInfo ci)
    {
        if (axis is DateTimeAxis or CategoryAxis)
        {
            return ((AxisBase)axis).FormatValue(value) ?? value.ToString("G", ci);
        }

        return value.ToString("G", ci);
    }
}
