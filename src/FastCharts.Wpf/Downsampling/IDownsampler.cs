
using System.Collections.Generic;
namespace FastCharts.Wpf.Downsampling
{
    /// <summary>
    /// Selects which points of a series to draw for a given pixel width.
    /// </summary>
    public interface IDownsampler
    {
        /// <summary>
        /// Returns the indices of the points to keep, in ascending order.
        /// </summary>
        IReadOnlyList<int> Downsample(double[] X, double[] Y, int pixelWidth, int maxPointsPerPixel = 2);
    }
}
