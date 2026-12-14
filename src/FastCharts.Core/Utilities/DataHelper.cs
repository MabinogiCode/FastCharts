using System;
using System.Collections.Generic;
using FastCharts.Core.Helpers;

namespace FastCharts.Core.Utilities;

/// <summary>
/// Helper methods for data processing operations.
/// </summary>
public static class DataHelper
{
    /// <summary>
    /// Calculates the minimum and maximum finite values from a collection in a single pass.
    /// Non-finite values (NaN, Infinity) are ignored. Returns (0, 0) if no finite values exist.
    /// </summary>
    /// <typeparam name="T">The type of elements in the collection.</typeparam>
    /// <param name="data">The collection of data points.</param>
    /// <param name="selector">Function to extract the value to compare.</param>
    /// <returns>A tuple containing the minimum and maximum finite values.</returns>
    public static (double Min, double Max) GetMinMax<T>(IList<T> data, Func<T, double> selector)
    {
        if (selector == null)
        {
            throw new ArgumentNullException(nameof(selector));
        }

        if (data == null || data.Count == 0)
        {
            return (0, 0);
        }

        var found = false;
        var min = double.PositiveInfinity;
        var max = double.NegativeInfinity;

        for (var i = 0; i < data.Count; i++)
        {
            var value = selector(data[i]);
            if (!ValidationHelper.IsFinite(value))
            {
                continue;
            }

            if (!found)
            {
                min = value;
                max = value;
                found = true;
            }
            else
            {
                if (value < min)
                {
                    min = value;
                }

                if (value > max)
                {
                    max = value;
                }
            }
        }

        return found ? (min, max) : (0, 0);
    }

    /// <summary>
    /// Calculates the minimum and maximum finite values from a collection with separate min/max selectors.
    /// Non-finite values are ignored. Returns (0, 0) if no finite values exist.
    /// </summary>
    /// <typeparam name="T">The type of elements in the collection.</typeparam>
    /// <param name="data">The collection of data points.</param>
    /// <param name="minSelector">Function to extract the minimum value candidate.</param>
    /// <param name="maxSelector">Function to extract the maximum value candidate.</param>
    /// <returns>A tuple containing the minimum and maximum finite values.</returns>
    public static (double Min, double Max) GetMinMax<T>(
        IList<T> data,
        Func<T, double> minSelector,
        Func<T, double> maxSelector)
    {
        if (minSelector == null)
        {
            throw new ArgumentNullException(nameof(minSelector));
        }

        if (maxSelector == null)
        {
            throw new ArgumentNullException(nameof(maxSelector));
        }

        if (data == null || data.Count == 0)
        {
            return (0, 0);
        }

        var found = false;
        var min = double.PositiveInfinity;
        var max = double.NegativeInfinity;

        for (var i = 0; i < data.Count; i++)
        {
            var item = data[i];
            var minValue = minSelector(item);
            var maxValue = maxSelector(item);

            if (ValidationHelper.IsFinite(minValue))
            {
                if (!found || minValue < min)
                {
                    min = minValue;
                }

                if (!found)
                {
                    max = minValue;
                    found = true;
                }
            }

            if (ValidationHelper.IsFinite(maxValue))
            {
                if (!found || maxValue > max)
                {
                    max = maxValue;
                }

                if (!found)
                {
                    min = maxValue;
                    found = true;
                }
            }
        }

        return found ? (min, max) : (0, 0);
    }
}
