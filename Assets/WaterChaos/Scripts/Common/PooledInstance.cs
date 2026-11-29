using UnityEngine;

namespace WaterChaos.Common
{
    /// <summary>Added by <see cref="PrefabPool"/> to every copy it makes: which prefab it came from and whether it waits in the pool.</summary>
    [DisallowMultipleComponent]
    public sealed class PooledInstance : MonoBehaviour
    {
        public GameObject Prefab { get; set; }
        public bool InPool { get; set; }
    }
}
