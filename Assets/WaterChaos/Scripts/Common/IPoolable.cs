namespace WaterChaos.Common
{
    /// <summary>
    /// A component on a pooled prefab that has to forget its last life when <see cref="PrefabPool"/> hands
    /// the object out again. Called while the object is still inactive, before its OnEnable.
    /// Not called for a freshly created object (its Awake does that job).
    /// </summary>
    public interface IPoolable
    {
        void OnTakenFromPool();
    }
}
