using System;

namespace FastCharts.Core.Axes.Ticks;

internal static class NiceTickerHelper
{
    public static double CalculateNiceStep(double rough)
    {
        if (double.IsNaN(rough) || double.IsInfinity(rough))
        {
            return 1.0;
        }

        var sign = rough < 0 ? -1 : 1;
        rough = Math.Abs(rough);
        if (rough <= 0)
        {
            return 1.0;
        }

        var exp = Math.Floor(Math.Log10(rough));
        var baseStep = Math.Pow(10, exp);
        if (baseStep <= 0 || double.IsInfinity(baseStep) || double.IsNaN(baseStep))
        {
            return sign * rough;
        }

        var m = rough / baseStep;
        double nice;
        if (m < 1.5)
        {
            nice = 1;
        }
        else if (m < 3)
        {
            nice = 2;
        }
        else if (m < 7)
        {
            nice = 5;
        }
        else
        {
            nice = 10;
        }

        return sign * nice * baseStep;
    }
}
