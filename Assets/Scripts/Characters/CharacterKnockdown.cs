using DG.Tweening;
using UnityEngine;
using WaterChaos.Common;
using WaterChaos.Interaction;
using WaterChaos.Soap;
using WaterChaos.Water;
using WaterChaos.Sounds;
using WaterChaos.Teammate;

namespace WaterChaos.Characters
{
    /// <summary>
    /// A strong stream of plain or toxic water, or of gasoline that does not burn, knocks the character down; soapy water
    /// never does (it lifts in a bubble). A teammate plays the "fall on the backside" animation (Animator state FallSit),
    /// sits, then plays GetUp and goes back to what it was doing; the player falls with the camera. They get up after at
    /// most a second on the ground (sooner once the stream stops; a teammate sits at least until the fall has played) and cannot be knocked down again for a moment, nor by the same unbroken
    /// stream: one stream knocks down once. The stream throws the character back along it, farther the stronger it is
    /// (<see cref="Knockback"/>), never through walls (CharacterController). A teammate turns to face the stream as it
    /// falls, so it lands on its back along the push; after getting up it turns to the nearest fire and carries on.
    /// Sits next to the character's collider, like every impact receiver.
    /// </summary>
    public sealed class CharacterKnockdown : MonoBehaviour, IWaterImpactReceiver, IFlameHitReceiver
    {
        private enum FallStyle
        {
            /// <summary>Fall and get-up animations of the model (teammates).</summary>
            Animation,

            /// <summary>The first-person camera drops and looks up (the player).</summary>
            Camera,
        }

        [Header("Knockdown")]
        [SerializeField] private FallStyle _style = FallStyle.Animation;

        [Tooltip("Impact force that counts as pushing, in newtons (N).")]
        [SerializeField, Min(0f)] private float _minForce = 40f;

        [Tooltip("How long the stream must keep pushing before the character falls, in seconds (s).")]
        [SerializeField, Min(0f)] private float _pushTime = 0.3f;

        [Tooltip("The character gets up this long after the stream stops pressing, in seconds (s).")]
        [SerializeField, Min(0f)] private float _recoverDelay = 1f;

        [Tooltip("The character gets up after lying this long even if the stream keeps pressing, in seconds (s).")]
        [SerializeField, Min(0f)] private float _maxLieTime = 1f;

        [Tooltip("After getting up the character cannot be knocked down for this long, in seconds (s).")]
        [SerializeField, Min(0f)] private float _immunityTime = 1.5f;

        [Header("Knockback")]
        [Tooltip("Push back along the stream at the knockdown force (Min Force), in meters (m).")]
        [SerializeField, Min(0f)] private float _minKnockback = 0.2f;

        [Tooltip("Push back at Full Force and above, in meters (m).")]
        [SerializeField, Min(0f)] private float _maxKnockback = 1.5f;

        [Tooltip("Stream force that throws the character the full distance, in newtons (N); the strongest stream gives 200 N.")]
        [SerializeField, Min(0f)] private float _fullForce = 200f;

        [Tooltip("How long the push back lasts, in seconds (s).")]
        [SerializeField, Min(0.05f)] private float _knockbackTime = 0.45f;

        [Header("Animation")]
        [Tooltip("The model's animator; needs the FallSit and GetUp states (Water Chaos/Build Teammate Fall Animations).")]
        [SerializeField] private Animator _animator;

        [Header("Camera")]
        [SerializeField] private Transform _camera;

        [Tooltip("How far the camera drops when the player falls, in meters (m).")]
        [SerializeField, Min(0f)] private float _cameraDrop = 1.2f;

        [Header("While Down")]
        [Tooltip("Switched off while lying (movement, look, the teammate's spray animation...).")]
        [SerializeField] private Behaviour[] _suspend = new Behaviour[0];

        [Header("Get Up")]
        [Tooltip("A teammate turns to the nearest burning fire within this distance, in meters (m); 0 = never turns.")]
        [SerializeField, Min(0f)] private float _fireSearchRadius = 30f;

        private static readonly int FallState = Animator.StringToHash("FallSit");
        private static readonly int GetUpState = Animator.StringToHash("GetUp");

        // Lengths of the FallSit and GetUp clips, and the shortest time sitting after the fall, in seconds (s).
        private const float FallTime = 0.55f;
        private const float GetUpTime = 1.1f;
        private const float MinSitTime = 0.6f;

        private SoapBubbleController _bubble;
        private CharacterController _body;
        private TeammateAim _aim;
        private int _restoreState;
        private Vector3 _cameraRestPosition;
        private Quaternion _cameraRestRotation;
        private Sequence _sequence;

        private float _pushed;
        private float _downSince;
        private float _immuneUntil;
        private float _lastFlame = float.NegativeInfinity;
        private float _lastPushTime = float.NegativeInfinity;
        private float _lastPushStep = -1f;
        private bool _gettingUp;

        // The strongest hit of the current push, in newtons (N), and the push back it started.
        private float _pushForce;
        private Vector3 _knockbackDirection;
        private float _knockbackDistance;
        private float _knockbackTravelled;
        private float _knockbackElapsed;

        // Got up while the stream still pressed: no new fall until it stops for a moment.
        private bool _waitForRelease;

        /// <summary>Lying on the ground (falling, down or getting up).</summary>
        public bool IsDown { get; private set; }

        private void Awake()
        {
            _bubble = GetComponent<SoapBubbleController>();
            _body = GetComponent<CharacterController>();
            // A teammate's aim turns the body to its target: on the ground it would spin the sitting body.
            _aim = GetComponentInChildren<TeammateAim>();
        }

        private void OnDestroy()
        {
            _sequence?.Kill();
        }

        // A burning stream hits too: its gasoline burns instead of pushing.
        public void ReceiveFlame(Vector3 point)
        {
            _lastFlame = Time.time;
        }

        public void ReceiveImpact(in WaterImpact impact)
        {
            // Soapy water lifts in a bubble instead; lit gasoline burns instead of pushing.
            if (impact.IsSoapy || impact.Force < _minForce)
                return;
            if (_waitForRelease)
            {
                _lastPushTime = Time.time;
                return;
            }
            if (Time.time < _immuneUntil)
                return;
            if (impact.Liquid.IsFlammable() && Time.time - _lastFlame < 0.3f)
                return;
            if (_bubble != null && _bubble.IsCarrying)
                return;

            // Several hits in one physics step count once.
            if (_lastPushStep != Time.fixedTime)
            {
                _lastPushStep = Time.fixedTime;
                _pushed += Time.fixedDeltaTime;
            }

            _lastPushTime = Time.time;
            _pushForce = Mathf.Max(_pushForce, impact.Force);
            if (!IsDown && _pushed >= _pushTime)
                KnockDown(impact.Direction, Knockback.Distance(_pushForce, _minForce, _fullForce, _minKnockback, _maxKnockback));
        }

        /// <summary>Slips (e.g. on ice): falls at once, toward <paramref name="direction"/>, and gets up as after a push.</summary>
        public void Slip(Vector3 direction)
        {
            if (IsDown || Time.time < _immuneUntil || (_bubble != null && _bubble.IsCarrying))
                return;

            _lastPushTime = Time.time;
            KnockDown(direction, 0f);
        }

        /// <summary>
        /// Thrown back (e.g. by toxic gas): falls at once and slides <paramref name="distance"/> (m) along
        /// <paramref name="direction"/>, never through walls, then gets up as after a push. False if it cannot fall now.
        /// </summary>
        public bool Throw(Vector3 direction, float distance)
        {
            if (IsDown || Time.time < _immuneUntil || (_bubble != null && _bubble.IsCarrying))
                return false;

            _lastPushTime = Time.time;
            KnockDown(direction, distance);
            return true;
        }

        private void Update()
        {
            if (!IsDown)
            {
                // The push has to be continuous: a short gap starts it over (and lets a new stream knock down again).
                if (Time.time - _lastPushTime > 0.2f)
                {
                    _pushed = 0f;
                    _pushForce = 0f;
                    _waitForRelease = false;
                }
                return;
            }

            MoveBack(Time.deltaTime);

            // A teammate sits at least until the fall has played and a moment more.
            float lying = Time.time - _downSince;
            bool sat = _style != FallStyle.Animation || lying >= FallTime + MinSitTime;
            if (!_gettingUp && sat && (Time.time - _lastPushTime > _recoverDelay || lying >= _maxLieTime))
                GetUp();
        }

        /// <param name="distance">How far it slides back, in meters (m); 0 = no push back (a slip).</param>
        private void KnockDown(Vector3 direction, float distance)
        {
            IsDown = true;
            _gettingUp = false;
            _downSince = Time.time;
            Sound.Play(SoundId.Knockdown, transform.position);
            Suspend(true);
            _sequence?.Kill();
            StartKnockback(direction, distance);

            if (_style == FallStyle.Camera)
                FallCamera();
            else
                PlayFall();
        }

        private void StartKnockback(Vector3 direction, float distance)
        {
            Vector3 flat = Vector3.ProjectOnPlane(direction, Vector3.up);
            _knockbackDirection = flat.sqrMagnitude > 0.0001f ? flat.normalized : -transform.forward;
            _knockbackDistance = distance;
            _knockbackTravelled = 0f;
            _knockbackElapsed = 0f;

            // The fall animation is backwards: face the push, so the body lands along it.
            if (_style == FallStyle.Animation && distance > 0f)
                transform.DORotateQuaternion(Quaternion.LookRotation(-_knockbackDirection), 0.15f).SetLink(gameObject);
        }

        // Slides back along the stream, fast at first, then slowing down; the CharacterController stops it at walls.
        private void MoveBack(float deltaTime)
        {
            if (_knockbackElapsed >= _knockbackTime || _body == null || !_body.enabled)
                return;

            _knockbackElapsed += deltaTime;
            float travelled = Knockback.Travelled(_knockbackDistance, _knockbackElapsed / _knockbackTime);
            _body.Move(_knockbackDirection * (travelled - _knockbackTravelled));
            _knockbackTravelled = travelled;
        }


        private void PlayFall()
        {
            if (_animator == null)
                return;

            _restoreState = _animator.GetCurrentAnimatorStateInfo(0).shortNameHash;
            _animator.CrossFadeInFixedTime(FallState, 0.1f);
        }

        private void FallCamera()
        {
            if (_camera == null)
                return;

            _cameraRestPosition = _camera.localPosition;
            _cameraRestRotation = _camera.localRotation;

            _sequence = DOTween.Sequence().SetLink(gameObject);
            _sequence.Append(_camera.DOLocalMove(_cameraRestPosition + Vector3.down * _cameraDrop, 0.45f).SetEase(Ease.OutBounce));
            _sequence.Join(_camera.DOLocalRotateQuaternion(Quaternion.Euler(-65f, 0f, 25f), 0.45f).SetEase(Ease.OutQuad));
        }

        private void GetUp()
        {
            _gettingUp = true;
            _sequence?.Kill();
            _sequence = DOTween.Sequence().SetLink(gameObject);

            if (_style == FallStyle.Camera && _camera != null)
            {
                _sequence.Append(_camera.DOLocalMove(_cameraRestPosition, 0.5f).SetEase(Ease.OutBack));
                _sequence.Join(_camera.DOLocalRotateQuaternion(_cameraRestRotation, 0.5f));
            }
            else if (_animator != null)
            {
                _animator.CrossFadeInFixedTime(GetUpState, 0.1f);
                _sequence.AppendInterval(GetUpTime);
                _sequence.AppendCallback(() => _animator.CrossFadeInFixedTime(_restoreState, 0.25f));

                Transform fire = FindNearestFire();
                if (fire != null)
                {
                    Vector3 look = Vector3.ProjectOnPlane(fire.position - transform.position, Vector3.up);
                    if (look.sqrMagnitude > 0.01f)
                        _sequence.Append(transform.DORotateQuaternion(Quaternion.LookRotation(look), 0.4f));
                }
            }

            _sequence.OnComplete(Recovered);
        }

        private void Recovered()
        {
            _immuneUntil = Time.time + _immunityTime;
            Suspend(false);
            IsDown = false;
            _gettingUp = false;
            _pushed = 0f;
            _waitForRelease = Time.time - _lastPushTime <= 0.2f;
        }

        private Transform FindNearestFire()
        {
            if (_fireSearchRadius <= 0f)
                return null;

            Transform best = null;
            float bestDistance = _fireSearchRadius;
            foreach (FireExtinguishHandler fire in FireExtinguishHandler.All)
            {
                if (!fire.IsBurning)
                    continue;

                float distance = Vector3.Distance(fire.transform.position, transform.position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = fire.transform;
                }
            }

            return best;
        }

        private void Suspend(bool suspend)
        {
            // Locks, not plain switching: a bubble or a pause may hold the same parts at the same time.
            foreach (Behaviour part in _suspend)
                SetLocked(part, suspend);
            SetLocked(_aim, suspend);
        }

        private void SetLocked(Behaviour part, bool locked)
        {
            if (part == null)
                return;
            if (locked)
                BehaviourLocks.Lock(part, this);
            else
                BehaviourLocks.Unlock(part, this);
        }
    }
}
