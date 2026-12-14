namespace FastCharts.Core.Interaction.Behaviors;

/// <summary>
/// Toggles the visibility of a series when its legend entry is clicked with the left button.
/// </summary>
public sealed class LegendToggleBehavior : IBehavior
{
    /// <inheritdoc />
    public bool OnEvent(ChartModel model, InteractionEvent ev)
    {
        if (ev.Type != PointerEventType.Down || ev.Button != PointerButton.Left)
        {
            return false;
        }

        if (model.InteractionState?.LegendHits == null)
        {
            return false;
        }

        var hits = model.InteractionState.LegendHits;
        for (var i = 0; i < hits.Count; i++)
        {
            var h = hits[i];
            if (ev.PixelX >= h.X && ev.PixelX <= h.X + h.Width && ev.PixelY >= h.Y && ev.PixelY <= h.Y + h.Height)
            {
                for (var s = 0; s < model.Series.Count; s++)
                {
                    if (ReferenceEquals(model.Series[s], h.SeriesReference))
                    {
                        var series = model.Series[s];
                        series.IsVisible = !series.IsVisible;
                        var legendItem = model.Legend.FindBySeries(series);
                        if (legendItem != null)
                        {
                            legendItem.IsVisible = series.IsVisible;
                        }

                        model.Invalidate();
                        ev.Handled = true;
                        return true;
                    }
                }
            }
        }

        return false;
    }
}
