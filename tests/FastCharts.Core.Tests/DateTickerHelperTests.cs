using System;
using FastCharts.Core.Axes.Ticks;
using Xunit;

namespace FastCharts.Core.Tests;

public class DateTickerHelperTests
{
    [Theory]
    [InlineData(0.01)] // Less than 1 hour / 24 -> Minute, 5
    [InlineData(1.0)] // 1 day -> Hour, 1
    [InlineData(5.0)] // 5 days -> Hour, 6
    [InlineData(30.0)] // 30 days -> Day, 1
    [InlineData(150.0)] // 150 days (weekly) -> Day, 7
    [InlineData(500.0)] // 500 days (monthly) -> Month, 1
    [InlineData(2000.0)] // 2000 days (quarterly) -> Month, 3
    [InlineData(5000.0)] // 5000 days (yearly) -> Year, 1
    public void ChooseUnitShouldSelectAppropriateUnitAndStep(double days)
    {
        // Act
        DateTickerHelper.ChooseUnit(days, out var unit, out var step);

        // Assert based on expected behavior
        switch (days)
        {
            case <= (1.0 / 24.0):
                Assert.Equal(TimeUnit.Minute, unit);
                Assert.Equal(5, step);
                break;
            case <= 2.0:
                Assert.Equal(TimeUnit.Hour, unit);
                Assert.Equal(1, step);
                break;
            case <= 10.0:
                Assert.Equal(TimeUnit.Hour, unit);
                Assert.Equal(6, step);
                break;
            case <= 40.0:
                Assert.Equal(TimeUnit.Day, unit);
                Assert.Equal(1, step);
                break;
            case <= 200.0:
                Assert.Equal(TimeUnit.Day, unit);
                Assert.Equal(7, step);
                break;
            case <= 800.0:
                Assert.Equal(TimeUnit.Month, unit);
                Assert.Equal(1, step);
                break;
            case <= 3650.0:
                Assert.Equal(TimeUnit.Month, unit);
                Assert.Equal(3, step);
                break;
            default:
                Assert.Equal(TimeUnit.Year, unit);
                Assert.Equal(1, step);
                break;
        }
    }

    [Fact]
    public void AlignShouldAlignSecondCorrectly()
    {
        // Arrange
        var input = new DateTime(2024, 3, 15, 14, 27, 33);
        var expected = new DateTime(2024, 3, 15, 14, 27, 30);

        // Act
        var result = DateTickerHelper.Align(input, TimeUnit.Second, 30);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void AlignShouldAlignMinuteCorrectly()
    {
        // Arrange
        var input = new DateTime(2024, 3, 15, 14, 27, 33);
        var expected = new DateTime(2024, 3, 15, 14, 15, 0);

        // Act
        var result = DateTickerHelper.Align(input, TimeUnit.Minute, 15);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void AlignShouldAlignHourCorrectly()
    {
        // Arrange
        var input = new DateTime(2024, 3, 15, 14, 27, 33);
        var expected = new DateTime(2024, 3, 15, 12, 0, 0);

        // Act
        var result = DateTickerHelper.Align(input, TimeUnit.Hour, 6);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void AlignShouldAlignDayCorrectly()
    {
        // Arrange
        var input = new DateTime(2024, 3, 15, 14, 27, 33);
        var expected = new DateTime(2024, 3, 15, 0, 0, 0);

        // Act
        var result = DateTickerHelper.Align(input, TimeUnit.Day, 1);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void AlignShouldAlignMonthCorrectly()
    {
        // Arrange
        var input = new DateTime(2024, 3, 15, 14, 27, 33);
        var expected = new DateTime(2024, 3, 1, 0, 0, 0);

        // Act
        var result = DateTickerHelper.Align(input, TimeUnit.Month, 1);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void AlignShouldAlignYearCorrectly()
    {
        // Arrange
        var input = new DateTime(2024, 3, 15, 14, 27, 33);
        var expected = new DateTime(2024, 1, 1, 0, 0, 0);

        // Act
        var result = DateTickerHelper.Align(input, TimeUnit.Year, 1);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void AddShouldAddSecondsCorrectly()
    {
        // Arrange
        var input = new DateTime(2024, 3, 15, 12, 0, 0);
        var expected = new DateTime(2024, 3, 15, 12, 0, 30);

        // Act
        var result = DateTickerHelper.Add(input, TimeUnit.Second, 30);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void AddShouldAddMinutesCorrectly()
    {
        // Arrange
        var input = new DateTime(2024, 3, 15, 12, 0, 0);
        var expected = new DateTime(2024, 3, 15, 12, 15, 0);

        // Act
        var result = DateTickerHelper.Add(input, TimeUnit.Minute, 15);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void AddShouldAddHoursCorrectly()
    {
        // Arrange
        var input = new DateTime(2024, 3, 15, 12, 0, 0);
        var expected = new DateTime(2024, 3, 15, 18, 0, 0);

        // Act
        var result = DateTickerHelper.Add(input, TimeUnit.Hour, 6);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void AddShouldAddDaysCorrectly()
    {
        // Arrange
        var input = new DateTime(2024, 3, 15, 12, 0, 0);
        var expected = new DateTime(2024, 3, 22, 12, 0, 0);

        // Act
        var result = DateTickerHelper.Add(input, TimeUnit.Day, 7);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void AddShouldAddMonthsCorrectly()
    {
        // Arrange
        var input = new DateTime(2024, 3, 15, 12, 0, 0);
        var expected = new DateTime(2024, 6, 15, 12, 0, 0);

        // Act
        var result = DateTickerHelper.Add(input, TimeUnit.Month, 3);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void AddShouldAddYearsCorrectly()
    {
        // Arrange
        var input = new DateTime(2024, 3, 15, 12, 0, 0);
        var expected = new DateTime(2026, 3, 15, 12, 0, 0);

        // Act
        var result = DateTickerHelper.Add(input, TimeUnit.Year, 2);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void ClampOADateShouldReturnValueWhenInRange()
    {
        // Arrange
        var validOADate = new DateTime(2024, 1, 1).ToOADate();

        // Act
        var result = DateTickerHelper.ClampOADate(validOADate);

        // Assert
        Assert.Equal(validOADate, result);
    }

    [Fact]
    public void ClampOADateShouldClampToMinValueWhenTooLow()
    {
        // Arrange: below minimum valid OA date (0100-01-01 = -657434.0)
        var tooLowOADate = -700000.0;

        // Act
        var result = DateTickerHelper.ClampOADate(tooLowOADate);

        // Assert
        Assert.Equal(-657434.0, result);
    }

    [Fact]
    public void ClampOADateShouldClampToMaxValueWhenTooHigh()
    {
        // Arrange
        var tooHighOADate = DateTime.MaxValue.ToOADate() + 1000;

        // Act
        var result = DateTickerHelper.ClampOADate(tooHighOADate);

        // Assert
        Assert.Equal(DateTime.MaxValue.ToOADate(), result);
    }

    [Theory]
    [InlineData("2024-02-15 14:27:33", 5)] // February with 29 days (leap year)
    [InlineData("2023-02-15 14:27:33", 5)] // February with 28 days (non-leap year)
    [InlineData("2024-01-31 14:27:33", 7)] // January with 31 days
    public void AlignWithDayUnitShouldRespectMonthBoundaries(string inputDate, int step)
    {
        // Arrange
        var input = DateTime.Parse(inputDate);

        // Act
        var result = DateTickerHelper.Align(input, TimeUnit.Day, step);

        // Assert
        Assert.Equal(input.Month, result.Month);
        Assert.Equal(input.Year, result.Year);
        Assert.Equal(0, result.Hour);
        Assert.Equal(0, result.Minute);
        Assert.Equal(0, result.Second);
        Assert.True(result.Day <= DateTime.DaysInMonth(input.Year, input.Month));
    }

    [Fact]
    public void AlignWithQuarterlyMonthsShouldAlignCorrectly()
    {
        // Arrange
        var julyInput = new DateTime(2024, 7, 15, 14, 27, 33);
        var novemberInput = new DateTime(2024, 11, 15, 14, 27, 33);

        // Act
        var julyResult = DateTickerHelper.Align(julyInput, TimeUnit.Month, 3);
        var novemberResult = DateTickerHelper.Align(novemberInput, TimeUnit.Month, 3);

        // Assert
        Assert.Equal(new DateTime(2024, 7, 1, 0, 0, 0), julyResult); // Q3
        Assert.Equal(new DateTime(2024, 10, 1, 0, 0, 0), novemberResult); // Q4
    }

    [Fact]
    public void AlignWithYearStepShouldAlignCorrectly()
    {
        // Arrange
        var input2024 = new DateTime(2024, 3, 15, 14, 27, 33);
        var input2027 = new DateTime(2027, 3, 15, 14, 27, 33);

        // Act
        var result2024 = DateTickerHelper.Align(input2024, TimeUnit.Year, 5);
        var result2027 = DateTickerHelper.Align(input2027, TimeUnit.Year, 10);

        // Assert
        Assert.Equal(new DateTime(2020, 1, 1, 0, 0, 0), result2024); // 2024 -> 2020 (5-year step)
        Assert.Equal(new DateTime(2020, 1, 1, 0, 0, 0), result2027); // 2027 -> 2020 (10-year step)
    }
}