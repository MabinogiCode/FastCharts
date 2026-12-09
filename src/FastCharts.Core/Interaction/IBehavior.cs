namespace FastCharts.Core.Interaction
{
    /// <summary>
    /// A behavior consumes interaction events and may update the model's InteractionState.
    /// Returns true if the event was handled and a redraw is desired.
    /// </summary>
    public interface IBehavior
    {
        /// <summary>
        /// Handles an interaction event; returns <c>true</c> when it was consumed and a redraw is wanted.
        /// </summary>
        bool OnEvent(ChartModel model, InteractionEvent ev);
    }
}
