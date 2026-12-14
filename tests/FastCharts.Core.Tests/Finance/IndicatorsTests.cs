using System;
using System.Collections.Generic;
using System.Linq;
using FastCharts.Core.Finance;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using Xunit;

namespace FastCharts.Core.Tests.Finance
{
    /// <summary>
    /// Tests for financial indicators (v1.3): SMA, EMA, Bollinger Bands
    /// </summary>
    public class IndicatorsTests
    {
        private static IReadOnlyList<PointD> Constant(double value, int count)
        {
            return Enumerable.Range(0, count).Select(i => new PointD(i, value)).ToList();
        }

        [Fact]
        public void SmaConstantInputReturnsConstantOutput()
        {
            var sma = Indicators.Sma(Constant(42, 10), 3);

            Assert.Equal(8, sma.Data.Count); // 10 - 3 + 1
            Assert.All(sma.Data, p => Assert.True(Math.Abs(p.Y - 42) < 1e-9));
            Assert.Equal("SMA 3", sma.Title);
        }

        [Fact]
        public void SmaKnownValuesAreCorrect()
        {
            var source = new[] { 1.0, 2.0, 3.0, 4.0, 5.0 }
                .Select((v, i) => new PointD(i, v)).ToList();

            var sma = Indicators.Sma(source, 3);

            // Windows: (1+2+3)/3=2, (2+3+4)/3=3, (3+4+5)/3=4
            Assert.Equal(new[] { 2.0, 3.0, 4.0 }, sma.Data.Select(p => p.Y).ToArray());
            Assert.Equal(2, sma.Data[0].X); // aligned on last point of window
        }

        [Fact]
        public void EmaKnownValuesAreCorrect()
        {
            var source = new[] { 2.0, 4.0, 6.0, 8.0 }
                .Select((v, i) => new PointD(i, v)).ToList();

            var ema = Indicators.Ema(source, 2);

            // Seed = SMA(2,4) = 3 ; alpha = 2/3
            // ema(6) = (6-3)*2/3 + 3 = 5 ; ema(8) = (8-5)*2/3 + 5 = 7
            Assert.Equal(3, ema.Data.Count);
            Assert.InRange(ema.Data[0].Y, (3.0) - (1e-9), (3.0) + (1e-9));
            Assert.InRange(ema.Data[1].Y, (5.0) - (1e-9), (5.0) + (1e-9));
            Assert.InRange(ema.Data[2].Y, (7.0) - (1e-9), (7.0) + (1e-9));
        }

        [Fact]
        public void EmaShorterThanPeriodReturnsEmptySeries()
        {
            var ema = Indicators.Ema(Constant(1, 3), 5);

            Assert.True(ema.IsEmpty);
        }

        [Fact]
        public void BollingerBandsConstantInputCollapsesToMiddle()
        {
            var bb = Indicators.BollingerBands(Constant(10, 30), 20, 2);

            Assert.Equal(11, bb.Middle.Data.Count);
            Assert.Equal(11, bb.Band.Data.Count);
            Assert.All(bb.Middle.Data, p => Assert.True(Math.Abs(p.Y - 10) < 1e-9));
            Assert.All(bb.Band.Data, b => Assert.True(Math.Abs(b.YHigh - b.YLow) < 1e-9));
        }

        [Fact]
        public void BollingerBandsVaryingInputEnvelopeContainsMiddle()
        {
            var rng = new Random(42);
            var source = Enumerable.Range(0, 100)
                .Select(i => new PointD(i, 50 + rng.NextDouble() * 10)).ToList();

            var bb = Indicators.BollingerBands(source, 20, 2);

            for (var i = 0; i < bb.Middle.Data.Count; i++)
            {
                Assert.True(bb.Band.Data[i].YLow < bb.Middle.Data[i].Y);
                Assert.True(bb.Band.Data[i].YHigh > bb.Middle.Data[i].Y);
                Assert.Equal(bb.Middle.Data[i].X, bb.Band.Data[i].X);
            }
        }

        [Fact]
        public void IndicatorsFromOhlcSeriesUseClosePrices()
        {
            var ohlc = new OhlcSeries(Enumerable.Range(0, 10)
                .Select(i => new OhlcPoint(i, 1, 2, 0.5, 7.0)));

            var sma = Indicators.Sma(ohlc, 5);

            Assert.All(sma.Data, p => Assert.True(Math.Abs(p.Y - 7.0) < 1e-9));
        }

        [Fact]
        public void IndicatorsInvalidArgumentsThrow()
        {
            Assert.Throws<ArgumentNullException>(() => Indicators.Sma((IReadOnlyList<PointD>)null!, 3));
            Assert.Throws<ArgumentOutOfRangeException>(() => Indicators.Sma(Constant(1, 5), 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Indicators.Ema(Constant(1, 5), -1));
        }

        [Fact]
        public void IndicatorsAreRenderableSeries()
        {
            var sma = Indicators.Sma(Constant(5, 20), 4);
            var bb = Indicators.BollingerBands(Constant(5, 30), 10);

            Assert.IsAssignableFrom<SeriesBase>(sma);
            Assert.IsAssignableFrom<SeriesBase>(bb.Middle);
            Assert.IsAssignableFrom<SeriesBase>(bb.Band);
        }
    }
}
