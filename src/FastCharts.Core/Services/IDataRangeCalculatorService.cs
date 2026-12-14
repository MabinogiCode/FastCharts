using System.Collections.Generic;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Series;

namespace FastCharts.Core.Services;

/// <summary>
/// Service for calculating data ranges from series and optional auto-fit annotations.
/// </summary>
public interface IDataRangeCalculatorService
{
    /// <summary>
    /// Computes the X range and the primary and secondary Y ranges covered by the series.
    /// </summary>
    DataRangeCalculationResult CalculateDataRanges(IEnumerable<SeriesBase> series);

    /// <summary>
    /// Computes the X range and primary/secondary Y ranges covered by the series and auto-fit annotations.
    /// </summary>
    DataRangeCalculationResult CalculateDataRanges(IEnumerable<SeriesBase> series, IEnumerable<IAnnotation>? annotations);
}