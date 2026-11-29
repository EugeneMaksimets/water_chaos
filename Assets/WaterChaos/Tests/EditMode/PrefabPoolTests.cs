using NUnit.Framework;
using UnityEngine;
using WaterChaos.Common;

namespace WaterChaos.Tests
{
    public class PrefabPoolTests
    {
        private sealed class ReuseCounter : MonoBehaviour, IPoolable
        {
            public int Reused;

            public void OnTakenFromPool()
            {
                Reused++;
            }
        }

        private GameObject _prefab;

        [SetUp]
        public void SetUp()
        {
            PrefabPool.Clear();
            _prefab = new GameObject("Prefab");
        }

        [TearDown]
        public void TearDown()
        {
            PrefabPool.Clear();
            Object.DestroyImmediate(_prefab);
            foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include))
            {
                if (go.name.StartsWith("Prefab") || go.name.StartsWith("Plain"))
                    Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Get_EmptyPool_CreatesActiveInstanceAtPosition()
        {
            GameObject instance = PrefabPool.Get(_prefab, new Vector3(1f, 2f, 3f), Quaternion.identity);

            Assert.AreNotSame(_prefab, instance);
            Assert.IsTrue(instance.activeSelf);
            Assert.AreEqual(new Vector3(1f, 2f, 3f), instance.transform.position);
            Assert.IsTrue(PrefabPool.IsPooled(instance));
        }

        [Test]
        public void Release_DeactivatesInstance()
        {
            GameObject instance = PrefabPool.Get(_prefab, Vector3.zero, Quaternion.identity);

            PrefabPool.Release(instance);

            Assert.IsFalse(instance.activeSelf);
        }

        [Test]
        public void ReleaseThenGet_ReusesSameInstanceAtNewPosition()
        {
            GameObject first = PrefabPool.Get(_prefab, Vector3.zero, Quaternion.identity);
            PrefabPool.Release(first);

            GameObject second = PrefabPool.Get(_prefab, new Vector3(5f, 0f, 0f), Quaternion.identity);

            Assert.AreSame(first, second);
            Assert.IsTrue(second.activeSelf);
            Assert.AreEqual(new Vector3(5f, 0f, 0f), second.transform.position);
        }

        [Test]
        public void Get_TwiceWithoutRelease_CreatesTwoInstances()
        {
            GameObject first = PrefabPool.Get(_prefab, Vector3.zero, Quaternion.identity);
            GameObject second = PrefabPool.Get(_prefab, Vector3.zero, Quaternion.identity);

            Assert.AreNotSame(first, second);
        }

        [Test]
        public void Get_Reused_CallsOnTakenFromPool_NotOnFirstCreate()
        {
            _prefab.AddComponent<ReuseCounter>();
            ReuseCounter instance = PrefabPool.Get(_prefab.GetComponent<ReuseCounter>(), Vector3.zero, Quaternion.identity);
            Assert.AreEqual(0, instance.Reused);

            PrefabPool.Release(instance.gameObject);
            PrefabPool.Get(_prefab, Vector3.zero, Quaternion.identity);

            Assert.AreEqual(1, instance.Reused);
        }

        [Test]
        public void Release_Twice_PoolsOnce()
        {
            GameObject instance = PrefabPool.Get(_prefab, Vector3.zero, Quaternion.identity);
            PrefabPool.Release(instance);
            PrefabPool.Release(instance);

            GameObject first = PrefabPool.Get(_prefab, Vector3.zero, Quaternion.identity);
            GameObject second = PrefabPool.Get(_prefab, Vector3.zero, Quaternion.identity);

            Assert.AreSame(instance, first);
            Assert.AreNotSame(instance, second);
        }

        [Test]
        public void Release_NotPooledObject_DestroysIt()
        {
            var plain = new GameObject("Plain");

            PrefabPool.Release(plain);

            Assert.IsTrue(plain == null);
        }

        [Test]
        public void Get_SkipsPooledInstanceDestroyedMeanwhile()
        {
            GameObject instance = PrefabPool.Get(_prefab, Vector3.zero, Quaternion.identity);
            PrefabPool.Release(instance);
            Object.DestroyImmediate(instance);

            GameObject fresh = PrefabPool.Get(_prefab, Vector3.zero, Quaternion.identity);

            Assert.IsTrue(fresh != null);
            Assert.IsTrue(fresh.activeSelf);
        }
    }
}
