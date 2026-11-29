using System.Collections.Generic;
using UnityEngine;

namespace WaterChaos.Common
{
    /// <summary>
    /// Reuses copies of prefabs instead of creating and destroying them (fires, toxic clouds, puddles, effects):
    /// <see cref="Get"/> hands out a free copy or makes a new one, <see cref="Release"/> switches the copy off and keeps it.
    /// Components that hold state reset it in <see cref="IPoolable.OnTakenFromPool"/>.
    /// Free copies wait, inactive, under one root object of the scene; copies destroyed meanwhile (e.g. a scene unload) are skipped.
    /// </summary>
    public static class PrefabPool
    {
        private static readonly Dictionary<GameObject, Stack<GameObject>> s_free = new Dictionary<GameObject, Stack<GameObject>>();
        private static readonly List<IPoolable> s_poolables = new List<IPoolable>();
        private static Transform s_root;

        // Domain reload on entering Play Mode is off in this project: start each run with an empty pool.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_free.Clear();
            s_root = null;
        }

        public static T Get<T>(T prefab, Vector3 position, Quaternion rotation, Transform parent = null) where T : Component
        {
            return Get(prefab.gameObject, position, rotation, parent).GetComponent<T>();
        }

        public static GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            GameObject instance = TakeFree(prefab);
            if (instance == null)
            {
                instance = Object.Instantiate(prefab, position, rotation, parent);
                instance.AddComponent<PooledInstance>().Prefab = prefab;
                return instance;
            }

            instance.GetComponent<PooledInstance>().InPool = false;
            instance.transform.SetParent(parent, false);
            instance.transform.SetPositionAndRotation(position, rotation);

            instance.GetComponentsInChildren(true, s_poolables);
            foreach (IPoolable poolable in s_poolables)
                poolable.OnTakenFromPool();
            s_poolables.Clear();

            instance.SetActive(true);
            return instance;
        }

        /// <summary>Switches a copy from <see cref="Get"/> off and keeps it for later; any other object is destroyed.</summary>
        public static void Release(GameObject instance)
        {
            if (instance == null)
                return;

            PooledInstance pooled = instance.GetComponent<PooledInstance>();
            if (pooled == null || pooled.Prefab == null)
            {
                DestroyObject(instance);
                return;
            }

            if (pooled.InPool)
                return;

            pooled.InPool = true;
            instance.SetActive(false);
            instance.transform.SetParent(Root(), false);

            if (!s_free.TryGetValue(pooled.Prefab, out Stack<GameObject> free))
            {
                free = new Stack<GameObject>();
                s_free.Add(pooled.Prefab, free);
            }

            free.Push(instance);
        }

        /// <summary>True if the object came from <see cref="Get"/> (so <see cref="Release"/> keeps it).</summary>
        public static bool IsPooled(GameObject instance)
        {
            return instance != null && instance.GetComponent<PooledInstance>() != null;
        }

        /// <summary>Destroys every free copy and forgets them (e.g. between tests).</summary>
        public static void Clear()
        {
            foreach (Stack<GameObject> free in s_free.Values)
            {
                foreach (GameObject instance in free)
                {
                    if (instance != null)
                        DestroyObject(instance);
                }
            }

            s_free.Clear();
            if (s_root != null)
                DestroyObject(s_root.gameObject);
            s_root = null;
        }

        private static GameObject TakeFree(GameObject prefab)
        {
            if (!s_free.TryGetValue(prefab, out Stack<GameObject> free))
                return null;

            while (free.Count > 0)
            {
                GameObject instance = free.Pop();
                if (instance != null)
                    return instance;
            }

            return null;
        }

        private static Transform Root()
        {
            if (s_root == null)
                s_root = new GameObject("[Pool]").transform;
            return s_root;
        }

        private static void DestroyObject(GameObject target)
        {
            if (Application.isPlaying)
                Object.Destroy(target);
            else
                Object.DestroyImmediate(target);
        }
    }
}
