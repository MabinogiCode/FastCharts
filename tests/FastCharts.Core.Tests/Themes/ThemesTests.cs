using FastCharts.Core;
using FastCharts.Core.Primitives;
using FastCharts.Core.Themes;
using Xunit;

namespace FastCharts.Core.Tests.Theming
{
    /// <summary>
    /// Tests for dynamic theme switching and custom palettes (v1.2)
    /// </summary>
    public class ThemesTests
    {
        [Fact]
        public void BuiltInThemesAreAvailableAsSingletons()
        {
            Assert.NotNull(ChartThemes.Light);
            Assert.NotNull(ChartThemes.Dark);
            Assert.NotNull(ChartThemes.HighContrast);
            Assert.Same(ChartThemes.Light, ChartThemes.Light);
        }

        [Fact]
        public void ChartModelThemeCanBeSwitchedAtRuntime()
        {
            using var model = new ChartModel();

            model.Theme = ChartThemes.Dark;
            Assert.Same(ChartThemes.Dark, model.Theme);

            model.Theme = ChartThemes.HighContrast;
            Assert.Same(ChartThemes.HighContrast, model.Theme);
        }

        [Fact]
        public void CustomThemeStartsFromBaseThemeValues()
        {
            var custom = new CustomTheme(ChartThemes.Dark);

            Assert.Equal(ChartThemes.Dark.PlotBackgroundColor, custom.PlotBackgroundColor);
            Assert.Equal(ChartThemes.Dark.SeriesPalette, custom.SeriesPalette);
        }

        [Fact]
        public void CustomThemePaletteAndColorsAreOverridable()
        {
            var palette = new[] { new ColorRgba(1, 2, 3), new ColorRgba(4, 5, 6) };
            var custom = new CustomTheme
            {
                SeriesPalette = palette,
                PlotBackgroundColor = new ColorRgba(10, 10, 10)
            };

            Assert.Equal(2, custom.SeriesPalette.Count);
            Assert.Equal(1, custom.SeriesPalette[0].R);
            Assert.Equal(10, custom.PlotBackgroundColor.G);
        }

        [Fact]
        public void HighContrastThemeUsesBlackBackgroundAndThickAxes()
        {
            var theme = ChartThemes.HighContrast;

            Assert.Equal(0, theme.PlotBackgroundColor.R);
            Assert.Equal(0, theme.PlotBackgroundColor.G);
            Assert.Equal(0, theme.PlotBackgroundColor.B);
            Assert.True(theme.AxisThickness > 1);
            Assert.NotEmpty(theme.SeriesPalette);
        }
    }
}
