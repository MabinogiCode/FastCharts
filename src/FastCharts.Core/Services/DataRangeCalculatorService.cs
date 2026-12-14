using System.Collections.Generic;
using FastCharts.Core.Abstractions;
using FastCharts.Core.Primitives;
using FastCharts.Core.Series;
using FastCharts.Core.Utilities;

namespace FastCharts.Core.Services;

/// <summary>
/// Default implementation of data range calculator service.
/// </summary>
public class DataRangeCalculatorService : IDataRangeCalculatorService
{
    /// <inheritdoc />
    public DataRangeCalculationResult CalculateDataRanges(IEnumerable<SeriesBase> series)
    {
        return CalculateDataRanges(series, null);
    }

    /// <summary>
    /// Calculates data ranges from the provided series and optional annotations marked with <see cref="IAnnotation.IncludeInAutoFit"/>.
    /// </summary>
    public DataRangeCalculationResult CalculateDataRanges(IEnumerable<SeriesBase> series, IEnumerable<IAnnotation>? annotations)
    {
        if (series == null)
        {
            return DataRangeCalculationResult.Empty;
        }

        var result = DataRangeAggregator.Aggregate(series, annotations);
        if (!result.HasX && !result.HasPrimary && !result.HasSecondary)
        {
            return DataRangeCalculationResult.Empty;
        }

        return new DataRangeCalculationResult(
            true,
            result.HasX,
            result.HasPrimary,
            result.HasSecondary,
            result.HasX ? DataRangeValidator.EnsureValidRange(result.XMin, result.XMax) : new FRange(0, 1),
            result.HasPrimary ? DataRangeValidator.EnsureValidRange(result.PrimaryYMin, result.PrimaryYMax) : new FRange(0, 1),
            result.HasSecondary ? DataRangeValidator.EnsureValidRange(result.SecondaryYMin, result.SecondaryYMax) : new FRange(0, 1));
    }
}
