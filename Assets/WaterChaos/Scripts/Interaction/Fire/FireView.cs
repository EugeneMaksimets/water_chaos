using System.Collections.Generic;
using UnityEngine;

namespace WaterChaos.Interaction
{
    /// <summary>
    /// Scales all child fire particles and the light by the fire intensity. Presentation only.
    /// Only the <see cref="MaxLitFires"/> burning fires nearest to the camera keep their light on (<see cref="FireLightBudget"/>).
    /// </summary>
    public sealed class FireView : MonoBehaviour
    {
        /// <summary>Most fire lights on at once.</summary>
        public const int MaxLitFires = 4;

        /// <summary>Seconds (s) between choices of the lit fires.</summary>
        private const float PickInterval = 0.25f;

        private static readonly List<FireView> s_burning = new List<FireView>();
        private static readonly List<Vector3> s_positions = new List<Vector3>();
        private static bool[] s_lit = new bool[16];
        private static float s_nextPick;

        [Header("Source")]
        [SerializeField]
        private FireExtinguishHandler _fire;

        [Header("Visuals")]
        [SerializeField]
        private Light _light;

        private ParticleSystem[] _particles;
        private float[] _baseEmissionRates;
        private float _baseLightIntensity;
        private bool _lightAllowed;

        // Domain reload on entering Play Mode is off in this project: start each run afresh.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_burning.Clear();
            s_nextPick = 0f;
        }

        private void Awake()
        {
            _particles = GetComponentsInChildren<ParticleSystem>();
            _baseEmissionRates = new float[_particles.Length];
            for (int i = 0; i < _particles.Length; i++)
                _baseEmissionRates[i] = _particles[i].emission.rateOverTimeMultiplier;

            if (_light != null)
                _baseLightIntensity = _light.intensity;
        }

        private void OnDisable()
        {
            s_burning.Remove(this);
        }

        private void Update()
        {
            float intensity = _fire.Intensity;

            for (int i = 0; i < _particles.Length; i++)
            {
                ParticleSystem.EmissionModule emission = _particles[i].emission;
                emission.rateOverTimeMultiplier = _baseEmissionRates[i] * intensity;
            }

            if (_light == null)
                return;

            // Only burning fires compete for a light.
            bool burning = intensity > 0f;
            bool listed = s_burning.Contains(this);
            if (burning && !listed)
                s_burning.Add(this);
            else if (!burning && listed)
                s_burning.Remove(this);

            if (Time.time >= s_nextPick)
                PickLitFires();

            bool on = burning && _lightAllowed;
            if (_light.enabled != on)
                _light.enabled = on;
            _light.intensity = _baseLightIntensity * intensity;
        }

        private static void PickLitFires()
        {
            s_nextPick = Time.time + PickInterval;
            Camera camera = Camera.main;
            if (camera == null)
                return;

            s_positions.Clear();
            foreach (FireView fire in s_burning)
                s_positions.Add(fire.transform.position);

            if (s_lit.Length < s_positions.Count)
                s_lit = new bool[s_positions.Count * 2];

            FireLightBudget.Pick(s_positions, camera.transform.position, MaxLitFires, s_lit);
            for (int i = 0; i < s_burning.Count; i++)
                s_burning[i]._lightAllowed = s_lit[i];
        }
    }
}
