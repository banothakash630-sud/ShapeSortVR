using System;
using System.Collections;
using Oculus.Interaction;
using ShapeSort.Core;
using UnityEngine;

namespace ShapeSort.Interaction
{
    /// <summary>
    /// A grabbable, throwable puzzle piece.
    ///
    /// Listens to the Interaction SDK <see cref="Grabbable"/> pointer events (hand grab, controller grab,
    /// distance grab all forward into the same Grabbable), drives the hover/grab highlight, and decides
    /// what happens after release:
    ///   - released inside a socket trigger  -> the socket validates it (snap or reject)
    ///   - comes to rest inside the placement zone -> stays where it is
    ///   - comes to rest anywhere else / hits the floor -> animates back to its start pose
    /// No Update(): state changes come from SDK events, physics callbacks and short coroutines.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class ShapeItem : MonoBehaviour
    {
        private enum State
        {
            Idle,
            Held,
            Settling,
            Returning,
            Placed
        }

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly WaitForSeconds SettlePollInterval = new WaitForSeconds(0.1f);

        [SerializeField] private ShapeType _shapeType;
        [SerializeField] private Grabbable _grabbable;
        [SerializeField] private Rigidbody _rigidbody;
        [SerializeField] private Renderer _renderer;

        [Tooltip("Interactables (hand grab, controller grab, distance grab) switched off while the shape " +
                 "animates home and permanently once it is locked into a socket.")]
        [SerializeField] private Behaviour[] _interactables = Array.Empty<Behaviour>();

        [Header("Highlight")]
        [SerializeField] private Color _hoverEmission = new Color(0.25f, 0.25f, 0.25f);
        [SerializeField] private Color _grabEmission = new Color(0.45f, 0.45f, 0.45f);

        [Header("Return / Snap")]
        [SerializeField, Min(0.1f)] private float _settleTimeout = 2.5f;
        [SerializeField, Min(0.05f)] private float _returnDuration = 0.6f;
        [SerializeField] private float _returnArcHeight = 0.15f;
        [SerializeField] private float _killPlaneY = -2f;

        public event Action<ShapeItem> Hovered;
        public event Action<ShapeItem> Grabbed;
        public event Action<ShapeItem> Released;
        public event Action<ShapeItem> ReturnedHome;

        public ShapeType Type => _shapeType;
        public bool IsPlaced => _state == State.Placed;
        public bool IsHeld => _state == State.Held;

        /// <summary>True while the shape animates back home; sockets it flies through must ignore it.</summary>
        public bool IsReturning => _state == State.Returning;

        private State _state = State.Idle;
        private Pose _homePose;
        private Vector3 _homeScale;
        private bool _holdsKinematicLock;
        private ShapeSocket _socketInRange;
        private int _zoneOverlapCount;
        private bool _isHovered;
        private MaterialPropertyBlock _propertyBlock;
        private Coroutine _activeRoutine;

        private void Awake()
        {
            _homePose = new Pose(transform.position, transform.rotation);
            _homeScale = transform.localScale;
            _propertyBlock = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            _grabbable.WhenPointerEventRaised += HandlePointerEvent;
        }

        private void OnDisable()
        {
            _grabbable.WhenPointerEventRaised -= HandlePointerEvent;
        }

        #region SDK pointer events

        private void HandlePointerEvent(PointerEvent evt)
        {
            if (_state == State.Placed || _state == State.Returning)
            {
                return;
            }

            bool hovered = _grabbable.PointsCount > 0;
            bool held = _grabbable.SelectingPointsCount > 0;

            if (hovered && !_isHovered && !held)
            {
                Hovered?.Invoke(this);
            }
            _isHovered = hovered;

            if (held && _state != State.Held)
            {
                StopActiveRoutine();
                _state = State.Held;
                Grabbed?.Invoke(this);
            }
            else if (!held && _state == State.Held)
            {
                _state = State.Idle;
                Released?.Invoke(this);
                HandleReleased();
            }

            RefreshHighlight();
        }

        private void HandleReleased()
        {
            if (_socketInRange != null)
            {
                _socketInRange.Evaluate(this);
                return;
            }

            _state = State.Settling;
            RunRoutine(SettleRoutine());
        }

        #endregion

        #region Physics callbacks

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent(out PlacementZone _))
            {
                _zoneOverlapCount++;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent(out PlacementZone _))
            {
                _zoneOverlapCount = Mathf.Max(0, _zoneOverlapCount - 1);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            bool loose = _state == State.Idle || _state == State.Settling;
            if (loose && collision.collider.GetComponentInParent<ReturnSurface>() != null)
            {
                ReturnHome();
            }
        }

        #endregion

        #region Called by sockets

        internal void EnterSocketRange(ShapeSocket socket) => _socketInRange = socket;

        internal void ExitSocketRange(ShapeSocket socket)
        {
            if (_socketInRange == socket)
            {
                _socketInRange = null;
            }
        }

        /// <summary>Correct placement: animate into the socket and disable all further grabbing.</summary>
        internal void LockInto(Transform snapPoint, float duration)
        {
            _state = State.Placed;
            _isHovered = false;
            RunRoutine(SnapRoutine(snapPoint, duration));
        }

        /// <summary>Wrong placement: short pause so the player sees the rejection, then fly home.</summary>
        internal void Reject(float delay)
        {
            _state = State.Returning;
            RunRoutine(ReturnRoutine(delay));
        }

        #endregion

        #region Public API

        /// <summary>Animates the shape back to where it started (no-op once placed).</summary>
        public void ReturnHome()
        {
            if (_state == State.Placed || _state == State.Returning || _state == State.Held)
            {
                return;
            }

            _state = State.Returning;
            RunRoutine(ReturnRoutine(0f));
        }

        /// <summary>Instantly restores the start pose and makes the shape grabbable again (task restart).</summary>
        public void ResetToStart()
        {
            StopActiveRoutine();
            SetKinematicLock(false);
            _state = State.Idle;
            _socketInRange = null;
            _isHovered = false;
            transform.SetPositionAndRotation(_homePose.position, _homePose.rotation);
            transform.localScale = _homeScale;
            StopMotion();
            SetInteractablesEnabled(true);
            RefreshHighlight();
        }

        /// <summary>Puts the shape straight into a socket without animation (restoring saved progress).</summary>
        public void PlaceInstantly(Transform snapPoint)
        {
            StopActiveRoutine();
            SetKinematicLock(true);
            _state = State.Placed;
            _isHovered = false;
            transform.SetPositionAndRotation(snapPoint.position, snapPoint.rotation);
            transform.localScale = _homeScale;
            SetInteractablesEnabled(false);
            RefreshHighlight();
        }

        #endregion

        #region Routines

        private IEnumerator SettleRoutine()
        {
            float deadline = Time.time + _settleTimeout;
            while (Time.time < deadline && !_rigidbody.IsSleeping() && transform.position.y > _killPlaneY)
            {
                yield return SettlePollInterval;
            }

            _activeRoutine = null;
            if (_state != State.Settling)
            {
                yield break;
            }

            _state = State.Idle;
            if (_zoneOverlapCount == 0)
            {
                ReturnHome();
            }
        }

        private IEnumerator ReturnRoutine(float delay)
        {
            // Wait one frame: we may be inside an SDK event callback, and disabling interactables
            // while the SDK is still dispatching that event is not safe.
            yield return null;
            SetInteractablesEnabled(false);
            StopMotion();
            SetKinematicLock(true);

            if (delay > 0f)
            {
                yield return new WaitForSeconds(delay);
            }

            Vector3 startPos = transform.position;
            Quaternion startRot = transform.rotation;
            for (float t = 0f; t < 1f; t += Time.deltaTime / _returnDuration)
            {
                float eased = Mathf.SmoothStep(0f, 1f, t);
                Vector3 pos = Vector3.Lerp(startPos, _homePose.position, eased);
                pos.y += Mathf.Sin(eased * Mathf.PI) * _returnArcHeight;
                transform.SetPositionAndRotation(pos, Quaternion.Slerp(startRot, _homePose.rotation, eased));
                yield return null;
            }

            transform.SetPositionAndRotation(_homePose.position, _homePose.rotation);
            SetKinematicLock(false);
            StopMotion();
            SetInteractablesEnabled(true);
            _state = State.Idle;
            _activeRoutine = null;
            RefreshHighlight();
            ReturnedHome?.Invoke(this);
        }

        private IEnumerator SnapRoutine(Transform snapPoint, float duration)
        {
            yield return null;
            SetInteractablesEnabled(false);
            StopMotion();
            SetKinematicLock(true);
            RefreshHighlight();

            Vector3 startPos = transform.position;
            Quaternion startRot = transform.rotation;
            Vector3 baseScale = _homeScale;
            for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(duration, 0.01f))
            {
                float eased = EaseOutBack(t);
                transform.SetPositionAndRotation(
                    Vector3.LerpUnclamped(startPos, snapPoint.position, eased),
                    Quaternion.SlerpUnclamped(startRot, snapPoint.rotation, Mathf.Clamp01(eased)));
                // Small scale "pop" while it seats.
                transform.localScale = baseScale * (1f + 0.12f * Mathf.Sin(t * Mathf.PI));
                yield return null;
            }

            transform.SetPositionAndRotation(snapPoint.position, snapPoint.rotation);
            transform.localScale = baseScale;
            _activeRoutine = null;
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float x = t - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }

        #endregion

        #region Helpers

        private void RunRoutine(IEnumerator routine)
        {
            StopActiveRoutine();
            _activeRoutine = StartCoroutine(routine);
        }

        private void StopActiveRoutine()
        {
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }
        }

        /// <summary>
        /// Uses the SDK's counted kinematic lock so we never fight Grabbable, which takes its own
        /// lock while the shape is held.
        /// </summary>
        private void SetKinematicLock(bool locked)
        {
            if (locked == _holdsKinematicLock)
            {
                return;
            }

            _holdsKinematicLock = locked;
            if (locked)
            {
                _rigidbody.LockKinematic();
            }
            else
            {
                _rigidbody.UnlockKinematic();
            }
        }

        private void StopMotion()
        {
            if (!_rigidbody.isKinematic)
            {
                _rigidbody.linearVelocity = Vector3.zero;
                _rigidbody.angularVelocity = Vector3.zero;
            }
        }

        private void SetInteractablesEnabled(bool enabled)
        {
            foreach (Behaviour interactable in _interactables)
            {
                if (interactable != null)
                {
                    interactable.enabled = enabled;
                }
            }
        }

        private void RefreshHighlight()
        {
            Color emission = Color.black;
            if (_state == State.Held)
            {
                emission = _grabEmission;
            }
            else if (_isHovered && _state != State.Placed && _state != State.Returning)
            {
                emission = _hoverEmission;
            }

            _renderer.GetPropertyBlock(_propertyBlock);
            _propertyBlock.SetColor(EmissionColorId, emission);
            _renderer.SetPropertyBlock(_propertyBlock);
        }

        #endregion
    }
}
