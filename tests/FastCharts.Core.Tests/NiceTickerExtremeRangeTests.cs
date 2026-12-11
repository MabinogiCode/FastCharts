using FastCharts.Core.Axes.Ticks;
using FastCharts.Core.Primitives;
using FluentAssertions;
using Xunit;

namespace FastCharts.Core.Tests
{
    public class NiceTickerExtremeRangeTests
    {
        [Fact]
        public void GetTicksShouldTerminateWhenStepIsBelowFloatingPointResolution()
        {
            var ticker = new NiceTicker();
            var range = new FRange(1e16, 1e16 + 4);

            var ticks = ticker.GetTicks(range, 1.0);
            var minors = ticker.GetMinorTicks(range, new double[] { 1e16, 1e16 + 2 });

            ticks.Count.Should().BeLessThanOrEqualTo(1001);
            minors.Count.Should().BeLessThanOrEqualTo(8001);
        }
    }
}
