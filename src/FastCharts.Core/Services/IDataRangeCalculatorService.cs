using System.Collections.Generic;
using FastCharts.Core.Series;

namespace FastCharts.Core.Services
{
    /// <summary>
    /// Service for calculating data ranges from series
    /// </summary>
    public interface IDataRangeCalculatorService
    {
        /// <summary>
        /// Computes the X range and the primary and secondary Y ranges covered by the series.
        /// </summary>
        DataRangeCalculationResult CalculateDataRanges(IEnumerable<SeriesBase> series);
    }
}