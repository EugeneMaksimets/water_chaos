namespace WaterChaos.Interaction
{
    /// <summary>
    /// When an extinguished fire may go back to the pool: only once nothing can light it again
    /// (no room re-lights it, it does not re-light itself outdoors, nothing keeps it, e.g. a flammable object)
    /// and it has been out for a moment, so its "out" sound and steam can finish.
    /// </summary>
    public static class FireRecycleRules
    {
        /// <param name="outFor">Seconds (s) since the fire went out.</param>
        /// <param name="delay">Seconds (s) an extinguished fire stays before it may go.</param>
        public static bool CanRecycle(bool burning, bool inArea, bool reignitesOutdoors, bool keepWhenOut,
            float outFor, float delay)
        {
            return !burning && !inArea && !reignitesOutdoors && !keepWhenOut && outFor >= delay;
        }
    }
}
