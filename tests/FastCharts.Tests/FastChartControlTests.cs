using System;
using System.Linq;
using System.Threading;
using FastCharts.Core;
using FastCharts.Core.Axes;
using FastCharts.Core.Interaction.Behaviors;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using FastCharts.Wpf.Controls;
using FastCharts.Wpf.Extensions;
using Xunit;

namespace FastCharts.Tests;

public class FastChartControlTests
{
    [Fact]
    public void MaxRefreshRateCoercesOutOfRangeValues()
    {
        RunOnStaThread(() =>
        {
            var chart = new FastChart();

            chart.MaxRefreshRate = 0;
            Assert.Equal(1, chart.MaxRefreshRate);

            chart.MaxRefreshRate = -50;
            Assert.Equal(1, chart.MaxRefreshRate);

            chart.MaxRefreshRate = 500;
            Assert.Equal(240, chart.MaxRefreshRate);

            chart.MaxRefreshRate = 60;
            Assert.Equal(60, chart.MaxRefreshRate);
        });
    }

    [Fact]
    public void AutoFitOnLoadFalsePreservesProgrammaticVisibleRange()
    {
        RunOnStaThread(() =>
        {
            using var model = new ChartModel();
            model.AddSeries(new LineSeries(new[] { new PointD(0, 0), new PointD(100, 100) }));
            model.XAxis.VisibleRange = new FRange(10, 20);
            model.YAxis.VisibleRange = new FRange(30, 40);

            var chart = new FastChart
            {
                AutoFitOnLoad = false,
                Model = model
            };

            Assert.Equal(new FRange(10, 20), model.XAxis.VisibleRange);
            Assert.Equal(new FRange(30, 40), model.YAxis.VisibleRange);
            Assert.NotNull(chart.Renderer);
        });
    }

    [Fact]
    public void UseDefaultBehaviorsFalseDoesNotInjectTooltipBehavior()
    {
        RunOnStaThread(() =>
        {
            using var model = new ChartModel();
            model.Behaviors.Clear();
            model.Behaviors.Add(new PanBehavior());

            var chart = new FastChart
            {
                UseDefaultBehaviors = false,
                Model = model
            };

            Assert.Single(model.Behaviors);
            Assert.IsType<PanBehavior>(model.Behaviors[0]);
            Assert.False(chart.UseDefaultBehaviors);
        });
    }

    [Fact]
    public void ReplacingModelDetachesPreviousModelForGarbageCollection()
    {
        WeakReference<ChartModel>? weakRef = null;

        RunOnStaThread(() =>
        {
            var chart = new FastChart();
            weakRef = AssignAndReplaceModel(chart);

            for (var i = 0; i < 3; i++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
            }

            Assert.False(weakRef.TryGetTarget(out _));
        });
    }

    [Fact]
    public void UseLogarithmicAxisExtensionsReplaceAxesOnChartModel()
    {
        using var model = new ChartModel();
        model.AddSeries(new LineSeries(new[] { new PointD(1, 1), new PointD(100, 1000) }));

        model.UseLogarithmicXAxis(10.0);
        model.UseLogarithmicYAxis(2.0);

        Assert.IsType<LogarithmicAxis>(model.XAxis);
        Assert.IsType<LogarithmicAxis>(model.YAxis);
        Assert.Equal(10.0, ((LogarithmicAxis)model.XAxis).LogBase);
        Assert.Equal(2.0, ((LogarithmicAxis)model.YAxis).LogBase);
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static WeakReference<ChartModel> AssignAndReplaceModel(FastChart chart)
    {
        var first = new ChartModel();
        chart.Model = first;
        var weakRef = new WeakReference<ChartModel>(first);
        chart.Model = new ChartModel();
        return weakRef;
    }

    private static void RunOnStaThread(Action action)
    {
        Exception? captured = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                captured = ex;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (captured != null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(captured).Throw();
        }
    }
}
