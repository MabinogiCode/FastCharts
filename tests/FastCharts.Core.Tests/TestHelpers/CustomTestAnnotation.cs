using FastCharts.Core.Abstractions;

namespace FastCharts.Core.Tests.TestHelpers;

internal sealed class CustomTestAnnotation : IAnnotation
{
    public string? Title { get; set; }

    public bool IsVisible { get; set; } = true;

    public int ZIndex { get; set; }

    public bool IncludeInAutoFit { get; set; }
}
