using System.Collections.Generic;
using FastCharts.Core.Interaction;

namespace FastCharts.Core.Services
{
    /// <summary>
    /// Service for managing chart interaction behaviors.
    /// </summary>
    public interface IBehaviorManager
    {
        /// <summary>
        /// Adds the default behaviors (crosshair, tooltip, zoom, pan, legend toggle...) when the list is empty.
        /// </summary>
        void ConfigureDefaultBehaviors(IList<IBehavior> behaviors);
        /// <summary>
        /// Adds a new behavior of type <typeparamref name="T"/> unless one is already present.
        /// </summary>
        void EnsureBehaviorType<T>(IList<IBehavior> behaviors) where T : IBehavior, new();
        /// <summary>
        /// Removes every behavior of type <typeparamref name="T"/>.
        /// </summary>
        void RemoveBehaviorType<T>(IList<IBehavior> behaviors) where T : IBehavior;
    }
}