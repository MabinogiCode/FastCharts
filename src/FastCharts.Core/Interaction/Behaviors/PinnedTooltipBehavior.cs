using System;
using System.Collections.Generic;
using System.Linq;
using FastCharts.Core.Axes;
using FastCharts.Core.Helpers;
using FastCharts.Core.Primitives;

namespace FastCharts.Core.Interaction.Behaviors;

/// <summary>
/// Enhanced tooltip behavior with pinning capabilities allowing users to pin multiple tooltips simultaneously.
/// </summary>
public sealed class PinnedTooltipBehavior : IBehavior
{
    /// <summary>
    /// Usage instructions for pinned tooltips.
    /// </summary>
    public static string UsageInstructions => "Right-click to pin tooltip • Right-click pinned tooltip to remove • Left-click pinned tooltip to toggle visibility";

    /// <summary>
    /// Maximum number of pinned tooltips allowed.
    /// </summary>
    public int MaxPinnedTooltips { get; set; } = 10;

    /// <summary>
    /// Whether to automatically remove oldest pinned tooltip when limit is reached.
    /// </summary>
    public bool AutoRemoveOldest { get; set; } = true;

    /// <summary>
    /// Distance threshold for detecting clicks on existing pinned tooltips (pixels).
    /// </summary>
    public double ClickDetectionRadius { get; set; } = 15.0;

    /// <summary>
    /// Whether pinned tooltips should be automatically repositioned on zoom/pan.
    /// </summary>
    public bool AutoRepositionOnTransform { get; set; } = true;

    /// <summary>
    /// Right-click pins the current tooltip (or removes the pinned one under the pointer);
    /// pinned tooltips follow zoom and pan in surface coordinates when <see cref="AutoRepositionOnTransform"/> is set.
    /// </summary>
    public bool OnEvent(ChartModel model, InteractionEvent ev)
    {
        if (ev.Handled)
        {
            return false;
        }

        model.InteractionState ??= new InteractionState();
        var state = model.InteractionState;

        return ev.Type switch
        {
            PointerEventType.Down when ev.Button == PointerButton.Right => HandleRightClick(state, ev),
            PointerEventType.Down when ev.Button == PointerButton.Left && ev.Modifiers.Ctrl => HandleCtrlClick(state),
            PointerEventType.Down when ev.Button == PointerButton.Left => HandleLeftClick(state, ev),
            PointerEventType.Move or PointerEventType.Wheel => RepositionPinnedTooltips(model, state, ev),
            _ => false
        };
    }

    private bool HandleRightClick(InteractionState state, InteractionEvent ev)
    {
        var existingTooltip = state.FindNearestPinnedTooltip(ev.PixelX, ev.PixelY, ClickDetectionRadius);
        if (existingTooltip != null)
        {
            state.UnpinTooltip(existingTooltip.Id);
            return true;
        }

        return PinNewTooltip(state);
    }

    private bool HandleCtrlClick(InteractionState state)
    {
        return PinNewTooltip(state);
    }

    private bool PinNewTooltip(InteractionState state)
    {
        if (string.IsNullOrEmpty(state.TooltipText) || !state.DataX.HasValue || !state.DataY.HasValue)
        {
            return false;
        }

        if (state.PinnedTooltips.Count >= MaxPinnedTooltips)
        {
            if (AutoRemoveOldest && state.PinnedTooltips.Count > 0)
            {
                var oldest = state.PinnedTooltips.OrderBy(t => t.CreatedAt).First();
                state.UnpinTooltip(oldest.Id);
            }
            else
            {
                return false;
            }
        }

        var pinned = state.PinCurrentTooltip($"Pin {state.PinnedTooltips.Count + 1}");
        return pinned != null;
    }

    private bool HandleLeftClick(InteractionState state, InteractionEvent ev)
    {
        var nearestTooltip = state.FindNearestPinnedTooltip(ev.PixelX, ev.PixelY, ClickDetectionRadius);
        if (nearestTooltip != null)
        {
            state.ToggleTooltipVisibility(nearestTooltip.Id);
            return true;
        }

        return false;
    }

    private bool RepositionPinnedTooltips(ChartModel model, InteractionState state, InteractionEvent ev)
    {
        if (!AutoRepositionOnTransform || state.PinnedTooltips.Count == 0)
        {
            return false;
        }

        var usePlotLayout = ev.SurfaceWidth > 0 && ev.SurfaceHeight > 0;
        PlotArea area = default;
        if (usePlotLayout)
        {
            area = PlotLayout.Compute(model, ev.SurfaceWidth, ev.SurfaceHeight);
            if (area.IsEmpty)
            {
                return false;
            }
        }

        var needsUpdate = false;
        for (var i = 0; i < state.PinnedTooltips.Count; i++)
        {
            var tooltip = state.PinnedTooltips[i];
            double newPixelX;
            double newPixelY;

            if (usePlotLayout)
            {
                var tx = AxisCoordinates.ToNormalized(model.XAxis, tooltip.DataPosition.X);
                var ty = AxisCoordinates.ToNormalized(model.YAxis, tooltip.DataPosition.Y);
                if (!ValidationHelper.AreValidCoordinates(tx, ty))
                {
                    continue;
                }

                newPixelX = area.Left + (tx * area.Width);
                newPixelY = area.Bottom - (ty * area.Height);
            }
            else
            {
                newPixelX = model.XAxis.Scale?.ToPixels(tooltip.DataPosition.X) ?? tooltip.PixelPosition.X;
                newPixelY = model.YAxis.Scale?.ToPixels(tooltip.DataPosition.Y) ?? tooltip.PixelPosition.Y;
            }

            if (Math.Abs(newPixelX - tooltip.PixelPosition.X) > 1.0 ||
                Math.Abs(newPixelY - tooltip.PixelPosition.Y) > 1.0)
            {
                tooltip.PixelPosition = new PointD(newPixelX, newPixelY);
                needsUpdate = true;
            }
        }

        return needsUpdate;
    }

    /// <summary>
    /// Gets statistics about current pinned tooltips.
    /// </summary>
    public static string GetPinnedTooltipsInfo(InteractionState state)
    {
        var visible = state.GetVisiblePinnedTooltips().Count();
        var total = state.PinnedTooltips.Count;

        if (total == 0)
        {
            return "No pinned tooltips";
        }

        return $"{visible}/{total} pinned tooltips visible";
    }

    /// <summary>
    /// Clears all pinned tooltips.
    /// </summary>
    public static void ClearAllPinnedTooltips(InteractionState state)
    {
        state.ClearAllPinnedTooltips();
    }

    /// <summary>
    /// Exports pinned tooltip data to a formatted string for analysis.
    /// </summary>
    public static string ExportPinnedTooltipsData(InteractionState state)
    {
        if (state.PinnedTooltips.Count == 0)
        {
            return "No pinned tooltips to export.";
        }

        var lines = new List<string>
        {
            "Pinned Tooltips Export",
            $"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}",
            $"Total: {state.PinnedTooltips.Count}",
            string.Empty
        };

        foreach (var tooltip in state.PinnedTooltips.OrderBy(t => t.DataPosition.X))
        {
            lines.Add($"Pin: {tooltip.Label ?? "Unlabeled"}");
            lines.Add($"  Position: X={tooltip.DataPosition.X:F3}, Y={tooltip.DataPosition.Y:F3}");
            lines.Add($"  Created: {tooltip.CreatedAt:HH:mm:ss}");
            lines.Add($"  Series: {tooltip.SeriesValues.Count}");

            foreach (var series in tooltip.SeriesValues)
            {
                lines.Add($"    {series.Title}: {series.Y:F3}");
            }

            lines.Add(string.Empty);
        }

        return string.Join(Environment.NewLine, lines);
    }
}
