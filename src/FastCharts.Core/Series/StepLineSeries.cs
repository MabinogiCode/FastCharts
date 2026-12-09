using System.Collections.Generic;

using FastCharts.Core.Primitives;

namespace FastCharts.Core.Series
{
    /// <summary>
    /// Line series drawn as horizontal and vertical steps instead of straight segments.
    /// </summary>
    public sealed class StepLineSeries : LineSeries
    {
        /// <summary>
        /// Gets or sets where the step happens (default <see cref="StepMode.Before"/>).
        /// </summary>
        public StepMode Mode { get; set; } = StepMode.Before;

        /// <summary>
        /// Initializes a new, empty <see cref="StepLineSeries"/>.
        /// </summary>
        public StepLineSeries() : base()
        {
        }

        /// <summary>
        /// Initializes a new <see cref="StepLineSeries"/> with the given points.
        /// </summary>
        public StepLineSeries(IEnumerable<PointD> points) : base(points)
        {
        }
    }
}
