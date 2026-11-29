using UnityEngine;

namespace WaterChaos.Common
{
    /// <summary>
    /// Plays a one-shot particle effect (a blast, a burst, a puff) from <see cref="PrefabPool"/>:
    /// the copy goes back to the pool by itself once its particles are gone, instead of being destroyed.
    /// The effect's root object needs the ParticleSystem; it must not loop.
    /// </summary>
    public static class PooledEffects
    {
        public static ParticleSystem Play(ParticleSystem prefab, Vector3 position, Quaternion rotation)
        {
            ParticleSystem effect = PrefabPool.Get(prefab, position, rotation);
            Start(effect);
            return effect;
        }

        public static GameObject Play(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            GameObject effect = PrefabPool.Get(prefab, position, rotation);
            ParticleSystem particles = effect.GetComponent<ParticleSystem>();
            if (particles != null)
                Start(particles);
            return effect;
        }

        private static void Start(ParticleSystem particles)
        {
            if (!particles.TryGetComponent(out ReleaseWhenStopped _))
            {
                particles.gameObject.AddComponent<ReleaseWhenStopped>();

                // A child that destroys itself would be missing from the next use of the copy.
                foreach (ParticleSystem part in particles.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ParticleSystem.MainModule partMain = part.main;
                    if (partMain.stopAction == ParticleSystemStopAction.Destroy)
                        partMain.stopAction = ParticleSystemStopAction.None;
                }

                // Unity then calls OnParticleSystemStopped instead of destroying the object.
                ParticleSystem.MainModule main = particles.main;
                main.stopAction = ParticleSystemStopAction.Callback;
            }

            particles.Clear(true);
            particles.Play(true);
        }

        private sealed class ReleaseWhenStopped : MonoBehaviour
        {
            private void OnParticleSystemStopped()
            {
                PrefabPool.Release(gameObject);
            }
        }
    }
}
