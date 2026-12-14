using System;
using System.Globalization;

namespace FastCharts.Core.Resampling;

/// <summary>
/// Statistics about a resampling operation.
/// </summary>
public readonly struct ResamplingStats : IEquatable<ResamplingStats>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ResamplingStats"/> struct.
    /// </summary>
    public ResamplingStats(int originalCount, int resampledCount, double reductionRatio, double elapsedMs)
    {
        OriginalCount = originalCount;
        ResampledCount = resampledCount;
        ReductionRatio = reductionRatio;
        ElapsedMs = elapsedMs;
    }

    /// <summary>
    /// Original number of data points.
    /// </summary>
    public int OriginalCount { get; }

    /// <summary>
    /// Number of points after resampling.
    /// </summary>
    public int ResampledCount { get; }

    /// <summary>
    /// Reduction ratio (0.0 to 1.0, where 0.1 = 90% reduction).
    /// </summary>
    public double ReductionRatio { get; }

    /// <summary>
    /// Time taken for resampling operation in milliseconds.
    /// </summary>
    public double ElapsedMs { get; }

    /// <summary>
    /// Percentage of data reduction (0-100%).
    /// </summary>
    public double ReductionPercentage => (1.0 - ReductionRatio) * 100.0;

    /// <inheritdoc />
    public bool Equals(ResamplingStats other)
    {
        return OriginalCount == other.OriginalCount &&
               ResampledCount == other.ResampledCount &&
               ReductionRatio.Equals(other.ReductionRatio) &&
               ElapsedMs.Equals(other.ElapsedMs);
    }

    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        return obj is ResamplingStats other && Equals(other);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        unchecked
        {
            var hash = OriginalCount;
            hash = (hash * 397) ^ ResampledCount;
            hash = (hash * 397) ^ ReductionRatio.GetHashCode();
            hash = (hash * 397) ^ ElapsedMs.GetHashCode();
            return hash;
        }
    }

    /// <summary>
    /// Determines whether two resampling statistics are equal.
    /// </summary>
    public static bool operator ==(ResamplingStats left, ResamplingStats right)
    {
        return left.Equals(right);
    }

    /// <summary>
    /// Determines whether two resampling statistics are not equal.
    /// </summary>
    public static bool operator !=(ResamplingStats left, ResamplingStats right)
    {
        return !left.Equals(right);
    }

    /// <summary>
    /// Returns a one-line summary of the operation.
    /// </summary>
    public override string ToString()
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            "Resampled {0:N0} → {1:N0} points ({2:F1}% reduction) in {3:F2}ms",
            OriginalCount,
            ResampledCount,
            ReductionPercentage,
            ElapsedMs);
    }
}
