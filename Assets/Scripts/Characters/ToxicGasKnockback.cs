using System;
using UnityEngine;
using WaterChaos.Interaction;
using WaterChaos.Surfaces;
using WaterChaos.ToxicReaction;

namespace WaterChaos.Characters
{
    /// <summary>
    /// Breathing the green gas of a toxic fire (<see cref="ToxicCloud"/>) without a gas mask throws the character
    /// back out of it: it falls, loses control for a moment and slides away from the cloud
    /// (<see cref="CharacterKnockdown.Throw"/>, never through walls). While down and for a while after getting up
    /// the gas leaves it alone, so there is always time to walk out (no stun lock).
    /// </summary>
    [RequireComponent(typeof(CharacterKnockdown))]
    public sealed class ToxicGasKnockback : MonoBehaviour
    {
        [Header("Knockback")]
        [Tooltip("How far the gas throws the character back, in meters (m).")]
        [SerializeField, Min(0f)] private float _distance = 2f;

        [Tooltip("After getting up the gas cannot throw the character again for this long, in seconds (s).")]
        [SerializeField, Min(0f)] private float _grace = 3f;

        [Tooltip("Seconds (s) between checks for gas around the body.")]
        [SerializeField, Range(0.02f, 1f)] private float _checkInterval = 0.1f;

        private CharacterKnockdown _knockdown;
        private ToxicExposure _exposure;
        private CharacterController _body;
        private float _graceUntil;
        private float _nextCheck;

        /// <summary>Raised when the gas throws this character back (e.g. to show a tip once).</summary>
        public event Action Thrown;

        private void Awake()
        {
            _knockdown = GetComponent<CharacterKnockdown>();
            _exposure = GetComponent<ToxicExposure>();
            _body = GetComponent<CharacterController>();
        }

        private void Update()
        {
            // Lying (from the gas or anything else) and a moment after: free to get out.
            if (_knockdown.IsDown)
            {
                _graceUntil = Time.time + _grace;
                return;
            }

            if (Time.time < _graceUntil || Time.time < _nextCheck)
                return;

            _nextCheck = Time.time + _checkInterval;
            if (_exposure != null && _exposure.IsProtected)
                return;

            Vector3 body = BodyPosition();
            ToxicCloud cloud = ToxicCloud.FindContaining(body);
            if (cloud == null)
                return;

            Vector3 away = Knockback.AwayFrom(cloud.Model.Center, body);
            if (_knockdown.Throw(away, _distance))
                Thrown?.Invoke();
        }

        private Vector3 BodyPosition()
        {
            return _body != null ? transform.TransformPoint(_body.center) : transform.position + Vector3.up;
        }
    }
}
