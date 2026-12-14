using System.Collections.Generic;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Axes;
using FastCharts.Core.Primitives;

namespace FastCharts.Core.Services;

/// <summary>
/// Default implementation of axis management service.
/// </summary>
public sealed class AxisManagementService : IAxisManagementService
{
    /// <inheritdoc />
    public IAxis<double> ReplaceXAxis(IAxis<double> currentAxis, IAxis<double> newAxis, IList<AxisBase> axesList)
    {
        if (newAxis == null)
        {
            return currentAxis;
        }

        newAxis.DataRange = currentAxis.DataRange;

        if (newAxis is AxisBase axisBase)
        {
            if (axesList.Count > 0)
            {
                axesList[0] = axisBase;
            }
            else
            {
                axesList.Add(axisBase);
            }
        }

        return newAxis;
    }

    /// <inheritdoc />
    public IAxis<double> ReplaceYAxis(IAxis<double> currentAxis, IAxis<double> newAxis, IList<AxisBase> axesList)
    {
        if (newAxis == null)
        {
            return currentAxis;
        }

        newAxis.DataRange = currentAxis.DataRange;

        if (newAxis is AxisBase axisBase && axesList.Count > 1)
        {
            axesList[1] = axisBase;
        }

        return newAxis;
    }

    /// <inheritdoc />
    public IAxis<double> ReplaceSecondaryYAxis(IAxis<double>? currentAxis, IAxis<double> newAxis, IList<AxisBase> axesList)
    {
        if (newAxis == null)
        {
            return currentAxis ?? new NumericAxis();
        }

        if (currentAxis != null)
        {
            newAxis.DataRange = currentAxis.DataRange;
        }

        if (newAxis is AxisBase axisBase)
        {
            if (axesList.Count > 2)
            {
                axesList[2] = axisBase;
            }
            else
            {
                while (axesList.Count < 2)
                {
                    axesList.Add(new NumericAxis());
                }

                axesList.Add(axisBase);
            }
        }

        return newAxis;
    }

    /// <inheritdoc />
    public IAxis<double> EnsureSecondaryYAxis(IAxis<double>? currentSecondaryAxis, IList<AxisBase> axesList)
    {
        if (currentSecondaryAxis != null)
        {
            return currentSecondaryAxis;
        }

        var newSecondaryAxis = new NumericAxis();
        if (axesList.Count > 2)
        {
            axesList[2] = newSecondaryAxis;
        }
        else
        {
            while (axesList.Count < 2)
            {
                axesList.Add(new NumericAxis());
            }

            axesList.Add(newSecondaryAxis);
        }

        return newSecondaryAxis;
    }

    /// <inheritdoc />
    public void UpdateScales(
        IAxis<double> xAxis,
        IAxis<double> yAxis,
        IAxis<double>? yAxisSecondary,
        IViewport viewport,
        double widthPx,
        double heightPx)
    {
        xAxis.VisibleRange = viewport.X;
        yAxis.VisibleRange = viewport.Y;

        if (xAxis is AxisBase xBase)
        {
            xBase.UpdateScale(0, widthPx);
        }

        if (yAxis is AxisBase yBase)
        {
            yBase.UpdateScale(heightPx, 0);
        }

        if (yAxisSecondary is AxisBase y2Base)
        {
            y2Base.UpdateScale(heightPx, 0);
        }
    }

    /// <inheritdoc />
    public void ClearAxisRanges(
        IAxis<double> xAxis,
        IAxis<double> yAxis,
        IAxis<double>? yAxisSecondary,
        IViewport viewport)
    {
        var defaultX = (xAxis as AxisBase)?.DefaultRange ?? new FRange(0, 1);
        var defaultY = (yAxis as AxisBase)?.DefaultRange ?? new FRange(0, 1);

        xAxis.DataRange = defaultX;
        yAxis.DataRange = defaultY;

        if (yAxisSecondary != null)
        {
            var defaultY2 = (yAxisSecondary as AxisBase)?.DefaultRange ?? new FRange(0, 1);
            yAxisSecondary.DataRange = defaultY2;
        }

        viewport.SetVisible(xAxis.DataRange, yAxis.DataRange);

        if (yAxisSecondary != null)
        {
            yAxisSecondary.VisibleRange = yAxisSecondary.DataRange;
        }
    }
}
