using System;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Axes;
using FastCharts.Core.Helpers;
using FastCharts.Core.Primitives;

namespace FastCharts.Core.Services;

/// <summary>
/// Default implementation of interaction service for handling chart zoom and pan operations.
/// </summary>
public sealed class InteractionService : IInteractionService
{
    /// <inheritdoc />
    public void ZoomAt(
        IAxis<double> xAxis,
        IAxis<double> yAxis,
        IAxis<double>? yAxisSecondary,
        double factorX,
        double factorY,
        double centerDataX,
        double centerDataY)
    {
        ValidateZoomParameters(factorX, factorY, centerDataX, centerDataY);

        var newX = ZoomAxis(xAxis, factorX, centerDataX);
        var newY = ZoomAxis(yAxis, factorY, centerDataY);

        ValidateResultingRanges(newX, newY);
        ApplyRanges(xAxis, yAxis, yAxisSecondary, newX, newY);
    }

    /// <inheritdoc />
    public void Pan(
        IAxis<double> xAxis,
        IAxis<double> yAxis,
        IAxis<double>? yAxisSecondary,
        double deltaDataX,
        double deltaDataY)
    {
        ValidatePanParameters(deltaDataX, deltaDataY);

        var xRange = xAxis.VisibleRange;
        var yRange = yAxis.VisibleRange;

        var newX = new FRange(xRange.Min + deltaDataX, xRange.Max + deltaDataX);
        var newY = new FRange(yRange.Min + deltaDataY, yRange.Max + deltaDataY);

        ValidateResultingRanges(newX, newY);
        ApplyRanges(xAxis, yAxis, yAxisSecondary, newX, newY);
    }

    private static FRange ZoomAxis(IAxis<double> axis, double factor, double centerData)
    {
        var range = axis.VisibleRange;
        if (!AxisCoordinates.IsLinear(axis))
        {
            var p = AxisCoordinates.ToNormalized(axis, range, centerData);
            if (!ValidationHelper.IsFinite(p))
            {
                p = 0.5;
            }

            var sub = AxisCoordinates.SubRange(axis, range, p - (p * factor), p + ((1.0 - p) * factor));
            return EnsureNonDegenerate(sub, range);
        }

        var newSize = range.Size * factor;
        var newMin = centerData - ((centerData - range.Min) * factor);
        var newMax = newMin + newSize;
        return EnsureNonDegenerate(new FRange(newMin, newMax), range);
    }

    private static FRange EnsureNonDegenerate(FRange candidate, FRange previous)
    {
        if (!ValidationHelper.IsFinite(candidate.Min) || !ValidationHelper.IsFinite(candidate.Max))
        {
            return candidate;
        }

        if (candidate.Max <= candidate.Min)
        {
            var half = Math.Max(Math.Abs(previous.Size) * 1e-6, Math.Abs(candidate.Min) * 1e-12);
            if (half <= 0)
            {
                half = 1e-12;
            }

            return new FRange(candidate.Min - half, candidate.Min + half);
        }

        return candidate;
    }

    private static void ApplyRanges(
        IAxis<double> xAxis,
        IAxis<double> yAxis,
        IAxis<double>? yAxisSecondary,
        FRange newX,
        FRange newY)
    {
        var oldY = yAxis.VisibleRange;
        xAxis.VisibleRange = newX;
        yAxis.VisibleRange = newY;

        if (yAxisSecondary != null)
        {
            AxisCoordinates.FollowRelative(yAxis, oldY, newY, yAxisSecondary);
        }
    }

    private static void ValidateZoomParameters(double factorX, double factorY, double centerDataX, double centerDataY)
    {
        if (!ValidationHelper.IsFinite(factorX) || factorX <= 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(factorX), factorX, "Zoom factor X must be finite and positive");
        }

        if (!ValidationHelper.IsFinite(factorY) || factorY <= 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(factorY), factorY, "Zoom factor Y must be finite and positive");
        }

        if (!ValidationHelper.IsFinite(centerDataX))
        {
            throw new ArgumentOutOfRangeException(nameof(centerDataX), centerDataX, "Center X must be finite");
        }

        if (!ValidationHelper.IsFinite(centerDataY))
        {
            throw new ArgumentOutOfRangeException(nameof(centerDataY), centerDataY, "Center Y must be finite");
        }
    }

    private static void ValidatePanParameters(double deltaDataX, double deltaDataY)
    {
        if (!ValidationHelper.IsFinite(deltaDataX))
        {
            throw new ArgumentOutOfRangeException(nameof(deltaDataX), deltaDataX, "Delta X must be finite");
        }

        if (!ValidationHelper.IsFinite(deltaDataY))
        {
            throw new ArgumentOutOfRangeException(nameof(deltaDataY), deltaDataY, "Delta Y must be finite");
        }
    }

    private static void ValidateResultingRanges(FRange newX, FRange newY)
    {
        if (!ValidationHelper.IsValidRange(newX))
        {
            throw new InvalidOperationException($"Resulting X range is invalid: [{newX.Min}, {newX.Max}]");
        }

        if (!ValidationHelper.IsValidRange(newY))
        {
            throw new InvalidOperationException($"Resulting Y range is invalid: [{newY.Min}, {newY.Max}]");
        }
    }
}
