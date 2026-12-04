using System;
using System.Collections;
using ShapeSort.Core;
using UnityEngine;

namespace ShapeSort.Interaction
{
    /// <summary>
    /// A target socket that accepts exactly one <see cref="ShapeType"/>.
    /// The trigger collider on this object is the "drop here" volume. Validation:
    ///   correct shape -> snap animation, grabbing disabled, socket turns green, particle burst
    ///   wrong shape (or socket already filled) -> socket flashes red, shape is sent back home
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ShapeSocket : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private ShapeType _accepts;
        [SerializeField] private Transform _snapPoint;

        [Tooltip("Renderers tinted to show the socket state (idle / preview / correct / wrong).")]
        [SerializeField] private Renderer[] _indicators = Array.Empty<Renderer>();
        [SerializeField] private ParticleSystem _successBurst;

        [Tooltip("Translucent preview of the expected shape, hidden once the socket is filled.")]
        [SerializeField] private GameObject _ghost;

        [Header("Colors")]
        [SerializeField] private Color _idleColor = new Color(0.55f, 0.6f, 0.68f);
        [SerializeField] private Color _previewColor = new Color(0.35f, 0.75f, 1f);
        [SerializeField] private Color _correctColor = new Color(0.2f, 0.85f, 0.35f);
        [SerializeField] private Color _wrongColor = new Color(0.95f, 0.2f, 0.2f);

        [Header("Timing")]
        [SerializeField, Min(0.05f)] private float _snapDuration = 0.35f;
        [SerializeField, Min(0f)] private float _rejectDelay = 0.35f;
        [SerializeField, Min(0.1f)] private float _wrongFlashDuration = 0.9f;

        /// <summary>Raised when the matching shape is locked in.</summary>
        public event Action<ShapeSocket, ShapeItem> Accepted;

        /// <summary>Raised when a non-matching shape is dropped in.</summary>
        public event Action<ShapeSocket, ShapeItem> Rejected;

        public ShapeType Accepts => _accepts;
        public ShapeItem Occupant { get; private set; }
        public bool IsOccupied => Occupant != null;
        public Transform SnapPoint => _snapPoint;

        private MaterialPropertyBlock _propertyBlock;
        private Coroutine _flashRoutine;
        private int _heldShapesInRange;

        private void Awake()
        {
            _propertyBlock = new MaterialPropertyBlock();
            SetIndicatorColor(_idleColor, 0f);
        }

        #region Trigger

        private void OnTriggerEnter(Collider other)
        {
            ShapeItem shape = other.attachedRigidbody != null ? other.attachedRigidbody.GetComponent<ShapeItem>() : null;
            // A shape flying home after a rejection passes through other sockets on its arc:
            // those sockets must not judge it again.
            if (shape == null || shape.IsPlaced || shape.IsReturning)
            {
                return;
            }

            shape.EnterSocketRange(this);
            if (shape.IsHeld)
            {
                _heldShapesInRange++;
                RefreshIdleColor();
            }
            else
            {
                // Thrown or rolled in without being held: validate straight away.
                Evaluate(shape);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            ShapeItem shape = other.attachedRigidbody != null ? other.attachedRigidbody.GetComponent<ShapeItem>() : null;
            if (shape == null)
            {
                return;
            }

            shape.ExitSocketRange(this);
            if (shape.IsHeld)
            {
                _heldShapesInRange = Mathf.Max(0, _heldShapesInRange - 1);
                RefreshIdleColor();
            }
        }

        #endregion

        /// <summary>Validates a released shape against this socket.</summary>
        public void Evaluate(ShapeItem shape)
        {
            _heldShapesInRange = 0;
            if (Occupant == shape)
            {
                return;
            }

            if (!IsOccupied && shape.Type == _accepts)
            {
                Occupant = shape;
                shape.LockInto(_snapPoint, _snapDuration);
                SetGhostVisible(false);
                StopFlash();
                SetIndicatorColor(_correctColor, 0.6f);
                if (_successBurst != null)
                {
                    _successBurst.Play();
                }
                Accepted?.Invoke(this, shape);
                return;
            }

            shape.Reject(_rejectDelay);
            StopFlash();
            _flashRoutine = StartCoroutine(WrongFlashRoutine());
            Rejected?.Invoke(this, shape);
        }

        /// <summary>Fills the socket without effects (used when restoring saved progress).</summary>
        public void FillInstantly(ShapeItem shape)
        {
            Occupant = shape;
            shape.PlaceInstantly(_snapPoint);
            SetGhostVisible(false);
            StopFlash();
            SetIndicatorColor(_correctColor, 0.6f);
        }

        /// <summary>Empties the socket and returns it to its idle look (task restart).</summary>
        public void Clear()
        {
            Occupant = null;
            _heldShapesInRange = 0;
            SetGhostVisible(true);
            StopFlash();
            SetIndicatorColor(_idleColor, 0f);
        }

        private IEnumerator WrongFlashRoutine()
        {
            float end = Time.time + _wrongFlashDuration;
            bool on = true;
            while (Time.time < end)
            {
                SetIndicatorColor(on ? _wrongColor : _idleColor, on ? 0.7f : 0f);
                on = !on;
                yield return new WaitForSeconds(0.15f);
            }

            _flashRoutine = null;
            RefreshIdleColor();
        }

        private void StopFlash()
        {
            if (_flashRoutine != null)
            {
                StopCoroutine(_flashRoutine);
                _flashRoutine = null;
            }
        }

        private void RefreshIdleColor()
        {
            if (IsOccupied || _flashRoutine != null)
            {
                return;
            }

            bool preview = _heldShapesInRange > 0;
            SetIndicatorColor(preview ? _previewColor : _idleColor, preview ? 0.4f : 0f);
        }

        private void SetGhostVisible(bool visible)
        {
            if (_ghost != null)
            {
                _ghost.SetActive(visible);
            }
        }

        private void SetIndicatorColor(Color color, float glow)
        {
            foreach (Renderer indicator in _indicators)
            {
                if (indicator == null)
                {
                    continue;
                }

                indicator.GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetColor(BaseColorId, color);
                _propertyBlock.SetColor(EmissionColorId, color * glow);
                indicator.SetPropertyBlock(_propertyBlock);
            }
        }
    }
}
