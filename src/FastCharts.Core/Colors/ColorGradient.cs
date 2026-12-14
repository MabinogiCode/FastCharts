using System;
using System.Collections.Generic;
using FastCharts.Core.Primitives;

namespace FastCharts.Core.Colors
{
    /// <summary>
    /// Continuous color ramp: linear interpolation between color stops sorted by position.
    /// </summary>
    public sealed class ColorGradient
    {
        private readonly ColorStop[] _stops;

        /// <summary>
        /// Initializes a gradient from at least two stops. Stops are sorted by position and
        /// positions are clamped to [0, 1].
        /// </summary>
        /// <param name="stops">Color stops.</param>
        public ColorGradient(IEnumerable<ColorStop> stops)
        {
            if (stops == null)
            {
                throw new ArgumentNullException(nameof(stops));
            }

            var list = new List<ColorStop>(stops);
            if (list.Count < 2)
            {
                throw new ArgumentException("A gradient needs at least two color stops.", nameof(stops));
            }

            for (var i = 0; i < list.Count; i++)
            {
                var pos = list[i].Position;
                if (double.IsNaN(pos))
                {
                    pos = 0.0;
                }
                else
                {
                    pos = Math.Min(1.0, Math.Max(0.0, pos));
                }

                list[i] = new ColorStop(pos, list[i].Color);
            }

            list.Sort((a, b) => a.Position.CompareTo(b.Position));
            _stops = list.ToArray();
        }

        /// <summary>
        /// Gets the number of color stops.
        /// </summary>
        public int StopCount => _stops.Length;

        /// <summary>
        /// Gets the ordered color stops of the gradient.
        /// </summary>
        public IReadOnlyList<ColorStop> Stops => _stops;

        /// <summary>
        /// Returns the color at normalized position <paramref name="t"/>. Values outside [0, 1]
        /// (and NaN) are clamped to the first or last stop.
        /// </summary>
        /// <param name="t">Position along the gradient.</param>
        public ColorRgba GetColor(double t)
        {
            if (double.IsNaN(t) || t <= _stops[0].Position)
            {
                return _stops[0].Color;
            }

            var last = _stops[_stops.Length - 1];
            if (t >= last.Position)
            {
                return last.Color;
            }

            for (var i = 1; i < _stops.Length; i++)
            {
                var hi = _stops[i];
                if (t > hi.Position)
                {
                    continue;
                }

                var lo = _stops[i - 1];
                var span = hi.Position - lo.Position;
                var f = span <= 0 ? 1.0 : (t - lo.Position) / span;
                return new ColorRgba(
                    Lerp(lo.Color.R, hi.Color.R, f),
                    Lerp(lo.Color.G, hi.Color.G, f),
                    Lerp(lo.Color.B, hi.Color.B, f),
                    Lerp(lo.Color.A, hi.Color.A, f));
            }

            return last.Color;
        }

        private static byte Lerp(byte a, byte b, double f)
        {
            return (byte)Math.Round(a + ((b - a) * f));
        }
    }
}
