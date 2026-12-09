namespace FastCharts.Core.Interaction;

/// <summary>
/// Kind of pointer or keyboard event.
/// </summary>
public enum PointerEventType
{
    /// <summary>
    /// No event.
    /// </summary>
    None,
    /// <summary>
    /// The pointer moved.
    /// </summary>
    Move,
    /// <summary>
    /// A button was pressed.
    /// </summary>
    Down,
    /// <summary>
    /// A button was released.
    /// </summary>
    Up,
    /// <summary>
    /// The pointer left the surface.
    /// </summary>
    Leave,
    /// <summary>
    /// The wheel was turned.
    /// </summary>
    Wheel,
    /// <summary>
    /// Keyboard key down event (P1-METRICS support)
    /// </summary>
    KeyDown
}
