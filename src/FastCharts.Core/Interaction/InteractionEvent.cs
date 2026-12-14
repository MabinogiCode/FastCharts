namespace FastCharts.Core.Interaction;

/// <summary>
/// Pointer or keyboard event, in surface pixels, passed to the behaviors of a chart.
/// </summary>
public sealed class InteractionEvent
{
    /// <summary>
    /// Gets or sets the kind of event.
    /// </summary>
    public PointerEventType Type { get; set; }
    /// <summary>
    /// Gets or sets the button involved (for press and release events).
    /// </summary>
    public PointerButton Button { get; set; }
    /// <summary>
    /// Gets or sets the modifier keys held during the event.
    /// </summary>
    public PointerModifiers Modifiers { get; set; }
    /// <summary>
    /// Gets or sets the pointer X position in pixels.
    /// </summary>
    public double PixelX { get; set; }
    /// <summary>
    /// Gets or sets the pointer Y position in pixels.
    /// </summary>
    public double PixelY { get; set; }
    /// <summary>
    /// Gets or sets the width in pixels of the surface the event comes from.
    /// </summary>
    public double SurfaceWidth { get; set; }
    /// <summary>
    /// Gets or sets the height in pixels of the surface the event comes from.
    /// </summary>
    public double SurfaceHeight { get; set; }
    /// <summary>
    /// Gets or sets the wheel movement; positive values mean scrolling up.
    /// </summary>
    public double WheelDelta { get; set; }

    /// <summary>
    /// Key pressed for keyboard events.
    /// </summary>
    public string? Key { get; set; }

    /// <summary>
    /// Gets or sets whether a higher-priority behavior has already consumed this event.
    /// </summary>
    public bool Handled { get; set; }

    /// <summary>
    /// Initializes a new empty instance of the <see cref="InteractionEvent"/> class.
    /// </summary>
    public InteractionEvent()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="InteractionEvent"/> class.
    /// </summary>
    public InteractionEvent(PointerEventType type, PointerButton button, PointerModifiers modifiers, double pixelX, double pixelY, double wheelDelta = 0, double surfaceWidth = 0, double surfaceHeight = 0, string? key = null)
    {
        Type = type;
        Button = button;
        Modifiers = modifiers;
        PixelX = pixelX;
        PixelY = pixelY;
        WheelDelta = wheelDelta;
        SurfaceWidth = surfaceWidth;
        SurfaceHeight = surfaceHeight;
        Key = key;
        Handled = false;
    }
}
