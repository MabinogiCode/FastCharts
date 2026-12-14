# Changelog

All notable changes to FastCharts will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### ✨ **Added**

- **Dynamic Y-axis margins**: `PlotLayout.Compute` and `PlotLayout.SecondaryAxisLabelWidth` automatically widen left/right plot margins when primary or secondary Y-axis tick labels exceed the default margin (e.g. scientific notation or long negative values), keeping labels, axis titles, and color bars unclipped.
- **Linux CI job**: `.github/workflows/dotnet.yml` now builds and tests `FastCharts.Core`, `FastCharts.Rendering.Skia`, and `FastCharts.Core.Tests` on `ubuntu-latest` in addition to Windows.

### 🔧 **Tooling**

- Replaced deprecated `actions/create-release@v1` with native `gh release create` in `nuget-publish.yml` and `nuget-prerelease.yml`, and avoided rebuilding during `dotnet test` (`--no-build`).
- Migrated NuGet publishing workflows to OIDC Trusted Publishing (`NuGet/login@v1`).

## [2.0.0] - 2026-12-14

### ⚠️ **Breaking Changes (v2.0)**

- **Cross-platform extensions moved out of `FastCharts.Wpf`** (preparing Avalonia, WinUI 3, and MAUI targets): `LogarithmicAxisExtensions` moved to `FastCharts.Core.Axes` and `ChartExportExtensions` moved to `FastCharts.Rendering.Skia.Extensions`.
- **Unified zoom convention on `ZoomAt`**: `ChartModel.ZoomAt` and `IInteractionService.ZoomAt` now use `scale > 1` to zoom in and `0 < scale < 1` to zoom out, matching `IViewport.Zoom` and `ZoomWheelBehavior`.
- **Unified series interfaces**: `SeriesBase` implements `ISeries`, and `LineSeries`, `BarSeries`, and `ScatterSeries` implement `ILineSeries`, `IBarSeries`, and `IScatterSeries`.
- **Observable series support value types directly and drop dead properties**: `IObservableSeries.ItemsSource` and `Observable*Series` constructors now accept `IEnumerable?` (allowing direct binding to `ObservableCollection<PointD>` and structs without boxing); removed unused `TitlePath`/`LabelPath` on `IObservableSeries`/`Observable*Series` and unused `UpperThreshold`/`LowerThreshold` on `ScientificNumberFormatter`.

- **Zero external dependencies in `FastCharts.Core` and no ReactiveUI coupling in `FastCharts.Wpf`**: `ReactiveUI`, `ReactiveUI.WPF`, `DynamicData`, and `System.Reactive` have been removed from the library packages. `ChartModel`, `InteractionState`, and `ChartViewModel` now inherit from a lightweight `ObservableObject` (`INotifyPropertyChanged`), and `ChartViewModel` commands use `DelegateCommand` (`ICommand`). Applications using ReactiveUI continue to work seamlessly via standard `INotifyPropertyChanged` (`WhenAnyValue`, etc.).
- **Unified logarithmic axis stack**: `LogNumericAxis`, `LogScale`, and `LogTicker` have been consolidated into `LogarithmicAxis`, `LogarithmicScale`, and `LogarithmicTicker` (with `MinPositiveValue`, `SetVisibleRangeByPowers`, `GetVisibleRangePowers`, `IsValidValue`, and `ClampValue` now on `LogarithmicAxis`).
- **Removed dead/obsolete v1 API surface**: removed unused DI container (`SimpleServiceContainer`, `ServiceCollectionExtensions`, `FastChartsOptions`), unused v1 abstractions (`INotifyPropertyChanged`, `IChartModelMvvm`, `ICommandSupport`, `IDownsampler`, `IHitTester`, `IPainter`, `ITextMeasurer`, `IRenderer`, `IRenderSurface`, `ISeries` in `Abstractions`, `Margin`, `RectD`, `NumericTicker*`, `SkiaPainter`, `SkiaTextMeasurer`, `RenderingHelper`, and legacy WPF `Axes`/`Contracts`/`Downsampling` types).
- **Consistent parameter validation**: `SkiaChartRenderer.ExportPng(model, stream, ...)` now throws `ArgumentNullException` when `destination` is `null` (matching `ExportPngAsync`); `ChartModel.AddSeries(null!)` throws `ArgumentNullException`; `StreamingLineSeries.MaxPointCount` rejects values `<= 0` with `ArgumentOutOfRangeException`.
- **`SkiaChartRenderer` implements `IDisposable`**: dispose renderer instances (or call `ClearCaches()`) to release native Skia `SKImage`/`SKPath` caches promptly.

### ✨ **Added**

- **Custom renderer extensibility**: `SkiaRenderContext`, `SkiaChartRenderer.RegisterSeriesRenderer<TSeries>`, and `SkiaChartRenderer.RegisterAnnotationRenderer<TAnnotation>` enable third-party series and annotations without modifying library source.
- **Completed chart features**:
  - `ChartModel.ShowTitle` (defaults to `false` to preserve default margins) renders `ChartModel.Title` above the plot with `PlotLayout.TitleReservedHeight`.
  - `PinnedTooltip` instances are rendered by `SkiaChartRenderer` and repositioned on zoom/pan/wheel using `PlotLayout` + `AxisCoordinates`.
  - `SeriesBase.ZIndex` controls series rendering order.
  - `AxisBase.ShowMinorTicks` draws minor tick marks on X, primary Y, and secondary Y axes.
  - `IAnnotation.IncludeInAutoFit` is honored by `AutoFitDataRange` for `AnnotationLine` and `AnnotationRange`.
  - `AxisBase.IsInverted` flips coordinate mapping, tick/grid layout, series/heatmap rendering, and pan/zoom/linked-axis interactions (e.g., depth charts with 0 at top).
- **WPF `FastChart` improvements**: added `AutoFitOnLoad` and `UseDefaultBehaviors` dependency properties, exposed `Renderer` property and `RenderError` event, added mouse capture during drag interactions, and replaced `DateTime.UtcNow` throttling with monotonic `Stopwatch.GetTimestamp()`.
- **Polymorphic `AxisBase`**: virtual `IsLinear`, `ToNormalized`, `FromNormalized`, `FormatValue`, `DefaultRange`, `CoerceRange`, and `SetVisibleRange` remove type-switch coupling across axes, ticks, and rendering.
- **Explicit series styling & axis titles**: added `SeriesBase.Color` (`ColorRgba?`), `LineSeries.LineStyle` (`Solid`, `Dashed`, `Dotted`, `DashDot`), and `AxisBase.Title` (with automatic `PlotLayout` margin reservation and rendering for X, Y, and secondary Y axes).
- **Data-binding error notification**: added `SeriesDataBinder.BindingError` event to surface property-path/conversion errors without crashing the UI thread.

### ⚡ **Performance**

- **O(1) streaming FIFO & O(log N) rolling window**: `StreamingLineSeries` is now backed by `PointRingBuffer` instead of `List<T>.RemoveRange(0, n)`, eliminating O(N) array shifts on every point.
- **O(N) Bollinger Bands**: replaced O(N * period) variance recalculation with a sliding window.
- **High-volume 100k–1M point LOD across all series types**: added direct pinned-buffer pixel rasterization in `ScatterLayer` (~11.3 ms / 88 FPS at 1M points on CPU, 10 KB/frame), pixel-column OHLC+volume aggregation in `OhlcLayer` (~25.3 ms at 1M candles), and pixel-column envelope aggregation in `BarLayer` (~12.6 ms / 80 FPS at 1M bars), with automatic switch back to detailed vector drawing when zoomed in; added `LargeVolumeRenderBenchmarks`.
- **Skia rendering hot path**: viewport culling added to `BarLayer`, `StackedBarLayer`, `OhlcLayer`, `ErrorBarLayer`, `ScatterLayer`, `HeatmapLayer` (non-linear), and `LineLayer.DrawMarkers`; hoisted `SKPaint` allocations out of loops in `OhlcLayer` and `StackedBarLayer`; shared single-pass tick computation between `GridLayer` and `AxesTicksLayer`; `SKShader.CreateLinearGradient` in `ColorBarLayer`; `GetRenderData` decimation used in `AreaBandLayer` and `StepLineLayer`; reusable scratch `SKPath` in `MarkerRenderer`; zero-copy `ListSegment` window slicing in `LineSeries`.
- **Zero-allocation mouse hover**: `FastChart.OnSkiaMouseMove` skips redraws when no behavior handles the event; `LegendHit` and `TooltipSeriesValue` are lightweight DTOs without `INotifyPropertyChanged` overhead.
- **Renderer & interaction hot paths**: cached `SkiaPaintPack` per theme on `SkiaChartRenderer`; eliminated LOH `SKColor[]` allocation in `HeatmapLayer.BuildBitmap` via row-wise premultiplied `Marshal.Copy`; enabled binary-search viewport slicing in `LineSeries.GetRenderData` even when `EnableAutoResampling == false`; added AABB pre-filtering in `NearestPointBehavior` for scatter series and incremental append fast path in `ObservableScatterSeries`.

### 🛠️ **Fixed (Audit Remediation)**

- **Tickers & numeric robustness**: fixed pre-1899 OA date clamping in `DateTickerHelper` (`-657434.0..DateTime.MaxValue.ToOADate()`), added sub-minute date steps (`1s`/`10s`/`1m`), guarded `NaN`/`Infinity`/`[-1e308, 1e308]` across `NiceTicker`, `DateTicker`, `CategoryTicker`, `LogarithmicTicker`, `LinearScale`, `LogarithmicScale`, `DataHelper.GetMinMax`, `ColorAxis`, `LttbResampler`, and `Indicators.Sma`; fixed `NaN` gap splitting on linear and logarithmic axes (`AxisCoordinates.ToNormalized` preserves `NaN`); fixed `HeatmapSeries` `long` index overflow; fixed exact change detection in `AxisBase.VisibleRange` for deep zoom at large magnitudes; fixed mojibake (`"?"` -> `"∞"` / `"-∞"` / `"→"`) in `ScientificNumberFormatter` and `RenderMetrics`.
- **Rendering purity & theming**: `SkiaChartRenderer.Render` no longer mutates `XAxis`/`YAxis.VisibleRange` on degenerate ranges; `RenderToBitmap` disposes `SKBitmap` on exception; `AxesTicksLayer` honors `LogarithmicAxis.NumberFormatter` and `DateTimeAxis` on Y; dark/light theme colors applied to tooltips and annotations; `ColorBarLayer` offsets past secondary Y axis labels; `TooltipSeriesValue` resolves exact series swatch colors and wraps palette indices modulo `palette.Count`.
- **Lifecycle & memory leaks**: `ChartModel.Dispose()` clears `Legend.Items`, `Annotations`, `LegendHits`, and `TooltipSeries` and raises internal `Disposing` so `ChartLinkGroup` (now using `WeakReference<ChartModel>`) auto-unlinks disposed models; `FastChart.OnUnloaded` clears renderer caches; `LegendToggleBehavior` marks `InteractionEvent.Handled = true` and syncs legend visibility; `LogarithmicAxisExtensions.UseLogarithmicXAxis`/`YAxis` now replace the axes on `ChartModel`; `SeriesDataBinder` handles `Dispose()` safely and batches initial `Configure(...)` refreshes.
- **Test suite licensing**: migrated all test projects off commercial `FluentAssertions` v8 to pure xUnit `Assert` (zero third-party assertion dependencies).
- **Zoom/pan & numeric stability**: bounded extreme wheel/viewport zoom and pan ranges against `double` overflow and zero-width collapse (`AxisViewport`, `ZoomWheelBehavior`, `InteractionService`); added double-precision Liang-Barsky segment clipping in `LineLayer` to preserve exact slopes under deep zoom; fixed boundary point clipping (`col == plotW` / `cellY == plotH`) in `ScatterLayer`, `BarLayer`, and `OhlcLayer`; fixed `CategoryTicker` to respect `approxStep` and `HistogramBuilder` for infinite spans; added range-aware formatting to `CompactNumberFormatter` / `NumericAxis.FormatValue` so zoomed and sub-millisecond ranges produce distinct tick labels.
- **Rendering, export & axis consistency**: `AxesTicksLayer` now draws multiline `\n` tick labels (e.g. `AdaptiveDateTimeFormatter`) and clips major ticks to `PlotRect`; `SkiaChartRenderer.ExportPngAsync` renders the bitmap on the calling thread before offloading PNG encoding/I/O, skips mutating interactive `LegendHits` on export, and keeps `IAxis<double>.Scale` synchronized with `PlotLayout` on interactive renders; removed manual pinned `GCHandle` in `ScatterLayer` in favor of native `SKBitmap` pixel copy.
- **Series, data binding & reactive invalidation**: fixed `StreamingLineSeries` sort-state tracking on unsorted initial data, overrode `AddPoint`/`AddPoints`/`ReplacePoints` to enforce `MaxPointCount`/rolling window, and capped initial `PointRingBuffer` capacity; fixed `SeriesDataBinder.RefreshThrottle` to operate as a true throttle during continuous streams; tracked in-place `LineSeries.Data` mutations via `TrackedPointList` and propagated visual property changes (`SeriesBase`, `AxisBase`, `LegendModel`, `ColorAxis`, `CategoryAxis`) to `ChartModel.Invalidated`; added `SyncRoot` locking to `GetXRange`/`GetYRange`/`TryGetRanges` across all series; honored `ObservableScatterSeries.MarkerOpacity` and filtered non-finite `StackedBarSeries` segments.
- **WPF & interaction correctness**: cancelled pending delayed redraws in `FastChart.OnUnloaded`, fixed duplicate `KeyDown` bubbling, marked `MouseWheel` handled only when consumed by a behavior, cleared canvas to transparent when `Model == null`, and removed stray `tests`/`demos` `<None>` items from `FastCharts.Wpf.csproj`; fixed `CrosshairBehavior` to honor `TooltipLocked` and format `DateTimeAxis`/`CategoryAxis` coordinates; reset `ChartViewModel.IsInitialized` and guarded null `Model` assignment.

### ✨ **Added (Previous Unreleased)**

- **Heatmap** (`HeatmapSeries`, `model.AddHeatmap(values, columns, rows, xMin, xMax, yMin, yMax)`): a uniform grid drawn as flat-colored cells; NaN cells stay empty. Values are row-major, row 0 is the lowest Y.
- **Color axis** (`model.ColorAxis`): `ColorGradient` / `ColorStop`, presets in `ColorGradients` (`Viridis` by default, `Heat`, `CoolWarm`, `Grayscale`), auto or fixed `Range`, `NoDataColor`, and a color bar drawn right of the plot (`IsVisible`, `Title`). `PlotLayout` reserves its room, so behaviors and renderer stay aligned.
- Heatmaps honor logarithmic axes (cells placed through the axis) and the secondary Y axis, are left out of the legend (the color bar is their legend), and render from a cached grid image: at 1000 x 1000 cells a frame costs ~6 ms cached versus ~34 ms when the values change (`HeatmapRenderBenchmarks`, short job). Demo: DemoApp.Net8 chart 11.

### 🧰 **Engineering**

- **XML documentation** on every public and protected member of Core, Rendering.Skia and Wpf; the `CS1591` suppression is gone, so the compiler now rejects undocumented public API.
- Warnings are errors everywhere (`Directory.Build.props`, benchmarks); the `IDE0011`/`SA1503` suppression in Core is removed and 36 brace-less statements fixed.
- Central NuGet package versions (`Directory.Packages.props`) and a root `NuGet.config` (nuget.org only).
- net48: `FastCharts.Wpf` pins `System.Buffers`, `System.Numerics.Vectors` and `System.Runtime.CompilerServices.Unsafe` (private assets, not added to the package dependencies), which removes the MSB3277 assembly-conflict warnings.
- Test and benchmark method names no longer contain underscores; CA1707 enforces it. Benchmark names change accordingly (`Cached_Simple` -> `CachedSimple`...).
- Repository harness: `CLAUDE.md`, `.github/copilot-instructions.md`, `.ai/`. `DEVELOPMENT_GUIDELINES.md` is merged into `CLAUDE.md`.

### ✨ **Added — "Analytics" (v1.5, in progress)**

- **Histogram with auto-binning** (P2-HISTOGRAM): `model.AddHistogram(values)` bins raw values into contiguous bars in one line. Bin count is chosen automatically (Sturges' rule) or can be fixed via `binCount`. NaN/infinities are ignored; all-identical values collapse to a single bar. The pure, unit-tested `HistogramBuilder.Build(values, binCount?)` returns a ready-to-add `BarSeries` (bars centered on each bin, width = bin width, Y = count).
- **Automatic redraw**: `FastChart` now redraws on its own when the model changes — theme/axes/margins, series or annotations added/removed, visible ranges (programmatic zoom, linked charts) and series data. New `SeriesBase.Changed` (raised by `AppendPoint`, `AddPoints`, `ReplacePoints`, bound collections...), `SeriesBase.NotifyChanged()` for direct `Data` edits, `ChartModel.Invalidated` / `ChartModel.Invalidate()` for view models, and `FastChart.Refresh()`. Changes raised from background threads are marshalled to the UI thread (at most one pending dispatch).
- `AxisCoordinates` (Core): shared data ↔ normalized axis mapping honoring logarithmic axes, used by the renderer and every interaction behavior.
- `BarSeries.GetAutoWidth()` / `StackedBarSeries.GetAutoWidth()`; `InteractionState.NearestYAxisIndex`.
- **Viewport-aware decimation**: `LineSeries.GetRenderData(width, visibleXRange)` resamples only the visible X window when data is sorted by X (binary search, one extra point per side) — zooming into a 1M-point series now reveals every point instead of a coarse whole-series LTTB. X ordering is tracked incrementally, unsorted data falls back to whole-series decimation.
- **Thread-safe series**: `SeriesBase.SyncRoot` guards series data. `LineSeries`/`StreamingLineSeries` mutate under it and raise events after releasing it; render layers, range aggregation and behaviors read under it — points may be appended from a background thread while the chart renders.
- `PlotLayout` / `PlotArea` (Core): one computation of the plot rectangle for the renderer, every behavior and `FastChart`.
- `DateTimeAxis.TryFromOADate`.
- **Metrics overlay is drawn**: `MetricsOverlayBehavior` (documented F3/F4/F5 shortcuts) was never rendered and `FastChart` never forwarded key presses to behaviors; both are wired now.

### 🛠️ **Fixed**

- **Transparent PNG export**: `transparentBackground: true` now leaves both the surface and the plot background unpainted (the theme colors used to be painted over the transparent bitmap). New overload `SkiaChartRenderer.Render(..., bool transparentBackground)`.
- **Extreme ranges**: axis/line-cache change detection uses a relative tolerance instead of an absolute 1e-15/1e-12, so ranges like `[0, 1e-16]` are no longer treated as empty; `ToNormalized`/`FromNormalized` no longer overflow for `[-1e308, 1e308]`; `DataRangeValidator` only widens exactly-zero spans; the renderer only substitutes a range when it is degenerate.
- **Log axes**: positive values down to 1e-300 are now representable (the fixed 1e-10 floor merged e.g. 1e-12 and 1e-11); `LogNumericAxis.SetVisibleRange` no longer overflows on huge values.
- **Secondary Y axis tick spacing**: the right axis used the primary axis' tick step, so ranges of different magnitude gave hundreds of labels or none; it now uses its own range.
- **`AreaSeries` fill**: the area polygon was closed diagonally (lower-left triangle missing); it now returns to the baseline at the first point.
- **Tickers could hang**: `NiceTicker` / `DateTicker` loops no longer spin forever when the step drops below floating-point resolution (huge magnitudes, deep zoom); loops are index-based and capped.
- **`ItemsSource = null` on observable series** now empties the series instead of keeping stale points.
- **`DataBindingConverter.ToDouble`**: `DateTime`/`DateTimeOffset` convert to OLE Automation dates (the unit of `DateTimeAxis`) instead of ticks; strings and fallback conversions use the invariant culture.
- **Zoom/pan were undone at the next frame**: the model kept the visible window twice (a `Viewport` and each axis' `VisibleRange`) and every render copied the viewport back onto the axes. Shift+drag zoom rectangle, `ChartModel.ZoomAt`/`Pan`, explicit `axis.VisibleRange` / `SetVisibleRange` and `ChartLinkGroup` sync were all reverted by the next render (linked charts could even ping-pong). `ChartModel.Viewport` is now a view over the axes: one source of truth.
- **Secondary Y axis mirrored the primary one**: series on `YAxisIndex = 1` were drawn with the primary range and the right axis showed primary values. The secondary axis now fits its own series and follows zoom/pan proportionally (it still mirrors the primary axis when it has no series).
- **Logarithmic axes were rendered linearly**: the renderer ignored the axis transform. Data, grid, ticks, tooltips, nearest-point and zoom/pan/rectangle interactions now honor `LogNumericAxis`/`LogarithmicAxis`. The line geometry cache is also keyed on axis identity (switching linear → log with the same range no longer reuses stale geometry).
- **Series colors**: every layer now resolves colors like the legend and tooltip do — `PaletteIndex` is honored for all series kinds, and hiding a series via the legend no longer shifts the colors of the following ones.
- **High-DPI**: on Windows display scaling ≠ 100%, the crosshair, selection rectangle, tooltip and zoom anchor were offset from the mouse (surface rendered in device pixels, input in DIPs). The chart now renders in DIPs on a scaled canvas (still crisp); text and strokes follow the system scaling.
- `FastChart` no longer overwrites the application-wide `Mouse.OverrideCursor` (uses its own `Cursor`), no longer steals keyboard focus when its template is applied (focuses on click instead), and detaches from the model on `Unloaded` (no leak of closed views by long-lived models).
- Nearest-point highlight ignored series visibility, snapped to points outside the visible area (clamped onto the border) and used the primary axis for secondary-axis series.
- Rendering performance: bars, stacked bars and candlesticks without an explicit width recomputed the automatic width for every bar (O(n²) per frame); `PixelMapper` boxed every coordinate.
- Release workflows: pre-release tags (`v1.5.0-beta1`) also triggered the stable *Publish NuGet Packages* workflow; version/tag values are now passed through environment variables and validated as SemVer; a failed `nuget push` now fails the job instead of logging a warning.
- README examples that did not compile (`Color = ColorRgba.Red`, `model.AddBehavior`, `ZoomBehavior`, `LineAnnotation`...) or did not work (rolling window fed with `DateTime.Ticks`).
- **Tooltip lock flipped on every pan**: the lock toggled on each left press, which is also how panning starts. It now toggles on a real click only (press and release without moving, without Shift).
- **Mouse-move cost on large series**: nearest-point and tooltip lookups scanned (and LINQ-sorted) every point on each move; they now binary-search the X window of line series.
- **Data binding off the UI thread**: throttled refreshes of observable series ran on the thread pool and enumerated the bound collection concurrently with the UI; they now run on the `SynchronizationContext` captured when the series is created.
- **Interactions offset with a secondary Y axis**: behaviors ignored the right margin widened for secondary-axis labels.
- **Date axis zoomed out far failed to render**: the date ticker overflowed `DateTime` near year 1/9999 and labels threw in `DateTime.FromOADate`; year steps now adapt (1, 2, 5, 10...) to keep about 20 ticks.
- LTTB's last bucket ignored the second-to-last point and averaged against the wrong point.
- `MetricsOverlayBehavior` resampled every line series at an assumed 800 px width each frame (evicting the renderer's cache) and showed placeholder characters in its detailed text.
- Source files and docs saved as Windows-1252 (garbled `×`, `•`, accents) converted to UTF-8; `docs/getting-started*.md` and `NUGET_README.md` rewritten against the real API (they referenced `Color`, `StrokeWidth`, `FillColor`, `StrokeDashArray`, `XAxis.Title`, `TooltipBehavior`... and missing pages).

### 🗑️ **Removed**

- `ChartModelEnhanced`: unused duplicate of `ChartModel` with its own bugs (auto-fit mutating the model from a thread-pool thread, mirrored secondary axis). Its `DynamicData` package reference in `FastCharts.Core` went with it (ReactiveUI still brings DynamicData transitively).
- Unused `System.Text.Json` dependency of `FastCharts.Rendering.Skia`.
- **`net6.0-windows` target of `FastCharts.Wpf`** (breaking for .NET 6 WPF apps): .NET 6 has been out of support since November 2024 and ReactiveUI's transitive dependencies no longer support it (build warnings), while `ReactiveUI.WPF` never shipped a net6 build. WPF apps on .NET 6 should move to .NET 8; `FastCharts.Core` and `FastCharts.Rendering.Skia` remain usable from .NET 6 through .NET Standard 2.0. CI and release workflows no longer install the .NET 6 runtime.

### 🔧 **Tooling**

- `check_one_type_per_file.py` recognized neither `sealed`, `static`, `abstract`, `readonly` nor interfaces/records, so it let most violations through; fixed, and the 8 files it then flagged were split.
- CI builds no longer pass `/p:TreatWarningsAsErrors=false`: the projects' warnings-as-errors setting is enforced.
- NuGet release notes now link to this changelog instead of hard-coded text (1.3.0 notes had shipped with 1.4.0).
- `DemoApp.Net48` builds as an empty placeholder on non-Windows hosts, so the whole solution builds on Linux/macOS.

### ⚠️ **Behavior changes**

- `SkiaChartRenderer` is documented as not thread-safe and now throws `InvalidOperationException` when `Render` is entered while another render runs on the same instance (previously silent cache corruption). Use one renderer and one model per concurrent render/export, including `*Async` calls.
- `LogNumericAxis.MinPositiveValue` / `AxisCoordinates.MinLogValue` changed from `1e-10` to `1e-300` (compile-time constants: recompile dependents).
- `DataBindingConverter.ToDouble(DateTime)` now returns `ToOADate()` (was `Ticks`); use `DateTimeToDouble(dt, DateTimeUnit.Ticks)` for the old value.
- A `null` `ItemsSource` on a binder/observable series clears the series.
- `ReplaceXAxis`/`ReplaceYAxis`/`ReplaceSecondaryYAxis` keep the visible range configured on the new axis (it used to be silently replaced at render time); call `AutoFitDataRange()` to refit.
- `AxisManagementService.UpdateScales` and `InteractionService.ZoomAt`/`Pan` no longer copy the primary Y range onto the secondary axis (proportional follow instead).
- Legend/tooltip swatches of `AreaSeries` and `StepLineSeries` now match their rendered color (each kind has its own palette sequence, as the layers always did).

## [1.4.0] - 2026-07-08

### ✨ **Added — "Large volumes & GPU"**

- **Opt-in GPU backend** (T-PERF-GPU): `FastChart.UseGpu` renders the chart through an OpenGL-backed `SKGLElement` instead of the default CPU raster `SKElement`. Default is `false` — the CPU path is untouched (the templated `SKElement` is reused as-is), so existing apps are unaffected. Set `UseGpu="True"` (or bind it) to offload rasterization to the GPU; the surface rebuilds live when the value changes. Visually validated pixel-identical to the CPU path on both .NET 8 and .NET Framework 4.8 demos. `GLWpfControl`/`OpenTK` ship transitively with `SkiaSharp.Views.WPF`, so no extra package references are needed.
- **Geometry caching** (T-PERF-CACHE): per-series `SKPath`/pixel cache in `LineLayer`, keyed on `LineSeries.DataVersion` + ranges + plot rect — identical frames are byte-for-byte reused (shipped in 1.4 dev, now released).
- **BenchmarkDotNet suite** (T-PERF-PROF): `benchmarks/FastCharts.Benchmarks` for measuring resampling/render costs (LTTB 1M points ≈ 4.8 ms).

### 🛠️ **Fixed**

- **Demo apps failed to start**: `DemoApp.Net48` crashed on first render with `FileLoadException` in `SkiaSharp.HandleDictionary..cctor` — SkiaSharp 3.x is built against older facade versions (`System.Runtime.CompilerServices.Unsafe` 4.0.4.1, `System.Buffers` 4.0.3.0) than the ones restored transitively, and `AutoGenerateBindingRedirects` did not bridge them. Added an explicit `app.config` with the missing binding redirects. (`DemoApp.Net8`'s `ReactiveUI.XamForms` `FileNotFoundException` was only a first-chance exception ReactiveUI catches internally — the app always ran fine outside the debugger.)

## [1.3.0] - 2026-07-05

### ✨ **Added — "Finance"**

- **Enhanced candlesticks** (P2-SERIES-CANDLESTICK): `OhlcSeries.BullColor`/`BearColor` (null = theme-derived, unchanged default), optional `OhlcPoint.Volume` and `ShowVolume` rendering volume bars in a bottom band of the plot (`VolumePaneRatio`, `VolumeOpacity`) colored bull/bear — the classic trading layout.
- **Financial indicators** (P3-FIN-INDICATORS, first batch): `Indicators.Sma`, `Indicators.Ema` (SMA-seeded), `Indicators.BollingerBands` (middle `LineSeries` + ±kσ `BandSeries`). All return ready-to-add series and accept either `IReadOnlyList<PointD>` or an `OhlcSeries` (Close prices). O(n) sliding-window SMA/EMA.
- **Linked charts** (P2-AX-LINK): `ChartLinkGroup` synchronizes the visible X range across models (price chart + indicator chart stay aligned under zoom/pan); survives axis replacement (e.g. switching to log X); `Remove`/`Dispose` unlink cleanly.
- **`AxisBase.VisibleRangeChanged` event**: raised on any visible-range change (zoom, pan, auto-fit) — the hook behind axis linking, also usable by apps.
- **Release from the browser**: the *Publish NuGet Packages* workflow now supports manual dispatch (Actions → Run workflow → enter version) — it creates the tag, builds, tests, publishes to NuGet and creates the GitHub release. No local git needed.

## [1.2.0] - 2026-07-05

### ✨ **Added — "Everyday chart"**

- **Markers on line series**: `ShowMarkers`, `MarkerSize`, `MarkerShape` moved to `LineSeries` (inherited by streaming & observable series) and now actually rendered. `MarkerShape` extended with `Diamond`, `Cross`, `Plus` (shared with scatter).
- **Spline smoothing** (P2-SERIES-SPLINE): `series.Smoothing = LineSmoothing.Spline` renders a smooth Catmull-Rom curve through the points (works with LTTB resampling).
- **SVG vector export** (P2-EXPORT-SVG): `SkiaChartRenderer.ExportSvg(model, stream, w, h)`, plus `ChartExportService.ExportToSvgFile/ExportToSvgString`. New optional capability interface `ISvgChartExporter` (non-breaking).
- **Dynamic themes** (P2-THEME-DYNAMIC): `ChartThemes.Light/Dark/HighContrast` singletons for one-liner runtime switching (`model.Theme = ChartThemes.Dark`), new `HighContrastTheme`, and mutable `CustomTheme` seeded from any base theme with overridable palette.
- **KISS chart kinds**: `model.AddSeries(data, ChartKind.Area|Scatter|Bar|StepLine, title)` — the dictionary one-liner now covers all basic series types.

### ⚠️ **Changed**

- Duplicate `FastCharts.Core.DataBinding.Series.MarkerShape` enum removed; the canonical `FastCharts.Core.Series.MarkerShape` is used everywhere (values preserved: Circle=0, Square=1, Triangle=2).

## [1.1.0] - 2026-07-05

### 🛠️ **Fixed — the library is now truly functional for streaming & MVVM**

- **StreamingLineSeries rendered nothing**: the series hid (`new`) `GetRenderData`/`GetXRange`/`GetYRange`/`Data` instead of overriding them. Renderers hold `LineSeries` references, so they always read the (empty) base data list. Streaming data is now stored in the base `LineSeries` list and `GetRenderData`/`GetXRange`/`GetYRange` are `virtual` — streamed points render, resample and auto-fit correctly.
- **Observable (MVVM) series could not be charted**: `ObservableLineSeries`, `ObservableScatterSeries` and `ObservableBarSeries` did not derive from `SeriesBase`, so they could not be added to `ChartModel.Series`. They now derive from `LineSeries`/`ScatterSeries`/`BarSeries` respectively and render like any other series while staying bound to their `ItemsSource`.
- **`RefreshThrottle` was ignored** in observable series: a positive throttle now coalesces refresh bursts into a single update (default remains `TimeSpan.Zero` = synchronous refresh).
- **Items added to a bound collection after the initial subscription were not observed** for `INotifyPropertyChanged`: per-item listeners now track adds/removes/replaces/resets.
- **SkiaSharp native assets on Linux**: test suite now runs cross-platform (Linux natives referenced in tests).

### ⚡ **Performance**

- **Zero-copy render path**: `LineSeries.GetRenderData` no longer calls `Data.ToArray()` on every frame (previously a full copy of the series — even 1M points — up to 60×/s). Small/non-resampled datasets return the backing list directly; resampled output is cached and invalidated by point count + viewport width.
- **Compiled property-path resolver**: new `CachedPropertyPathResolver` (default for data binding) compiles property access chains into cached delegates instead of reflecting per item per refresh.
- **Allocation-free series color resolution**: the Skia renderer no longer allocates `List<T>` per series per frame to find palette indexes.
- **StreamingLineSeries appends**: no more LINQ `ToArray`/`OrderByDescending` per append; single-pass min/max tracking.

### ✨ **Added**

- **KISS quick-plot API**: `model.AddSeries(myDictionary)` plots a `Dictionary<double, double>` as a sorted line in one call (also `model.AddSeries(doubleValues)` with index as X, `LineSeries(IEnumerable<KeyValuePair<double, double>>)`, `LineSeries(IEnumerable<double>)` and `ToLineSeries()` extensions).
- `LineSeries.ReplacePoints(IEnumerable<PointD>)`: single-operation content swap for data-binding scenarios.
- `SeriesDataBinder`: reusable data-binding engine (collection + item observation, throttling, property paths) used by all observable series and available for custom series.
- `CachedPropertyPathResolver.Instance`: high-performance path resolver usable standalone.

### ⚠️ **Changed**

- `ObservableSeriesBase<T>` was removed; observable series now inherit their renderable counterparts. The `IObservableSeries` / `IObservableSeries<T>` contracts are unchanged. (The 1.0.0 observable series could not be attached to a chart, so no functional consumer is affected.)
- `ScatterSeries` and `BarSeries` are no longer `sealed` (enables observable variants).
- `FastCharts.Core.Examples.ServiceConfigurationExample` was removed from the shipped assembly (example code now lives in documentation).

## [1.0.0] - 2025-12-15

### 🎉 **PHASE 1 COMPLETE - MAJOR RELEASE**

This is the first stable release of FastCharts with all Phase 1 features implemented and production-ready.

### ✨ **Added**

#### Core Features
- **Multi-Axis Support** (P1-AX-MULTI): Independent left/right Y axes with series attachment via `YAxisIndex`
- **Logarithmic Axes** (P1-AX-LOG): Base-10 and custom base logarithmic scaling with `LogScale`, `LogTicker`, and `ScientificNumberFormatter`
- **Category Axes** (P1-AX-CAT): Discrete string labels with custom spacing for bar charts and categorical data
- **Annotations System**: 
  - Line annotations (P1-ANN-LINE): Horizontal/vertical lines with labels and styling
  - Range annotations (P1-ANN-RANGE): Filled bands between two values for highlighting ranges

#### Export & Rendering
- **PNG Export** (P1-EXPORT-PNG): High-quality image export with sync/async methods
- **Clipboard Support**: Direct copy-to-clipboard functionality for charts
- **Cross-Platform Rendering**: SkiaSharp-based rendering engine supporting Windows, macOS, and Linux

#### Performance & Real-Time
- **LTTB Decimation** (P1-RESAMPLE-LTTB): Largest Triangle Three Buckets algorithm for massive dataset visualization (10M+ points)
- **Streaming Series** (P1-STREAM-APPEND): `StreamingLineSeries` with rolling windows and efficient real-time append API
- **Performance Metrics** (P1-METRICS): Complete metrics system with FPS tracking, memory monitoring, and overlay display

#### Interactions
- **Pinned Tooltips** (P1-TOOLTIP-PIN): Multi-tooltip support with right-click pinning and data export
- **Interactive Behaviors**: Pan, zoom, crosshair, nearest point tracking
- **Keyboard Shortcuts**: F3 (toggle metrics), F4 (detail level), F5 (reset metrics)

#### Architecture & Quality
- **Clean Architecture**: Modular design with Core, Rendering.Skia, and WPF packages
- **MVVM Support**: Full ReactiveUI integration with data binding and commands
- **Multi-Framework Support**: .NET Standard 2.0, .NET Framework 4.8, .NET 6, .NET 8
- **594 Unit Tests**: Comprehensive test coverage with 100% pass rate
- **Guidelines Compliance**: SA1402, English documentation, proper code formatting

### 🎨 **Design & Branding**
- **Mabinogi Icon**: Added custom branding icon to all NuGet packages
- **Bilingual Documentation**: Complete Getting Started guides in English and French
- **Professional NuGet Metadata**: Rich package descriptions with proper icons and links

### 🛠️ **Developer Experience**
- **Automated Release Pipeline**: GitHub Actions workflows for tag-based NuGet publishing  
- **Release Scripts**: PowerShell automation for local and remote releases
- **Comprehensive Documentation**: Getting started, API reference, performance guides
- **Example Projects**: Working demos for WPF applications

### 📊 **Series Types**
- `LineSeries`: High-performance line charts with markers and styling
- `ScatterSeries`: Scatter plots with customizable markers  
- `BarSeries`: Bar charts with grouping and baseline support
- `StackedBarSeries`: Stacked bar visualization
- `AreaSeries`: Filled area charts
- `BandSeries`: Range/band visualization with high/low values
- `OhlcSeries`: Open-High-Low-Close financial charts
- `ErrorBarSeries`: Error bar visualization
- `StepLineSeries`: Step-line charts
- `StreamingLineSeries`: Real-time streaming with rolling windows

### 🎯 **Target Applications**
- Financial trading platforms and market analysis
- Real-time IoT dashboards and system monitoring
- Scientific data visualization and research tools
- Business intelligence and KPI dashboards  
- Desktop applications with rich data visualization needs

### 🌐 **Platform Support**
- **Windows**: Full WPF integration + cross-platform rendering
- **macOS**: Cross-platform rendering via Core + Rendering.Skia
- **Linux**: Cross-platform rendering via Core + Rendering.Skia
- **Framework Targets**: .NET Standard 2.0, .NET Framework 4.8, .NET 6, .NET 8

### 📦 **NuGet Packages**
- `FastCharts.Core` 1.0.0: Core algorithms and abstractions
- `FastCharts.Rendering.Skia` 1.0.0: Cross-platform rendering engine  
- `FastCharts.Wpf` 1.0.0: WPF controls and MVVM integration

### ⚡ **Performance Benchmarks**
- **Rendering**: Up to 60 FPS for interactive charts
- **Memory**: Optimized for datasets up to 10M points
- **Streaming**: Real-time updates with 1K+ points/second capability
- **Decimation**: LTTB algorithm maintains visual fidelity while ensuring performance

---

## Development Phases

### ✅ **Phase 1 Complete (v1.0.0)**
All 13 planned Phase 1 features have been implemented and tested:
- Multi-axis support
- Logarithmic axes  
- Category axes
- Line and range annotations
- PNG export with clipboard
- LTTB decimation
- Streaming series
- Pinned tooltips
- Performance metrics system

### 🗺️ **Phase 2 Planned**
Upcoming features for future releases:
- Pie/Donut charts (P2-SERIES-PIE)
- HeatMap visualization (P2-HEATMAP)  
- SVG export (P2-EXPORT-SVG)
- Enhanced data binding (P2-DATA-BIND)
- Financial indicators (RSI, MACD, Bollinger Bands)
- 3D visualization capabilities

---

**🚀 FastCharts v1.0.0 - Production Ready for the .NET Community!**