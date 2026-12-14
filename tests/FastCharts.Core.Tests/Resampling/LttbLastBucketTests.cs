using System.Linq;
using FastCharts.Core.Primitives;
using FastCharts.Core.Resampling;


using Xunit;

namespace FastCharts.Core.Tests.Resampling;

public class LttbLastBucketTests
{
    [Fact]
    public void SecondToLastPointIsACandidateOfTheLastBucket()
    {
        // Arrange: 10 points, 4 kept -> buckets [1, 5) and [5, 9); the spike sits at index 8
        var data = Enumerable.Range(0, 10).Select(i => new PointD(i, i == 8 ? 100 : 0)).ToList();

        // Act
        var result = new LttbResampler().Resample(data, 4);

        // Assert
        Assert.Equal(4, result.Count);
        Assert.Contains(new PointD(8, 100), result);
        Assert.Equal(data[0], result[0]);
        Assert.Equal(data[9], result[result.Count - 1]);
    }
}
