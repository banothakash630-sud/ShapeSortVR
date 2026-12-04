using System.Collections.Generic;
using Oculus.Interaction;
using Oculus.Interaction.Input;
using ShapeSort.Core;
using ShapeSort.UI;
using UnityEngine;
using UnityEngine.UI;

namespace ShapeSort.Interaction
{
    /// <summary>
    /// Bonus gesture: pinch with BOTH index fingers and hold for <see cref="_holdSeconds"/> to reset the scene.
    /// Ignored while any hand interactor is selecting something, so a two-handed grab or a UI click never
    /// triggers it. A radial progress ring shows while holding. Evaluated on the SDK's hand-update event.
    /// </summary>
    public class PinchResetGesture : MonoBehaviour
    {
        [SerializeField, Interface(typeof(IHand))] private Object _leftHand;
        [SerializeField, Interface(typeof(IHand))] private Object _rightHand;

        [Tooltip("Hand interactors (grab, ray, poke...). If any of them is selecting, the gesture is ignored.")]
        [SerializeField, Interface(typeof(IInteractorView))]
        private List<Object> _handInteractors = new List<Object>();

        [SerializeField] private PuzzleManager _puzzle;
        [SerializeField, Min(0.2f)] private float _holdSeconds = 1.5f;

        [Header("Progress UI")]
        [SerializeField] private UIFader _progressFader;
        [SerializeField] private Image _progressFill;

        private IHand LeftHand => _leftHand as IHand;
        private IHand RightHand => _rightHand as IHand;

        private float _heldFor;
        private bool _triggered;
        private float _lastEvaluateTime;

        private void OnEnable()
        {
            RightHand.WhenHandUpdated += Evaluate;
            _lastEvaluateTime = Time.time;
        }

        private void OnDisable()
        {
            RightHand.WhenHandUpdated -= Evaluate;
        }

        private void Evaluate()
        {
            float now = Time.time;
            float delta = now - _lastEvaluateTime;
            _lastEvaluateTime = now;

            if (!IsGestureActive())
            {
                if (_heldFor > 0f || _triggered)
                {
                    _heldFor = 0f;
                    _triggered = false;
                    _progressFader.FadeOut();
                }
                return;
            }

            if (_triggered)
            {
                return;
            }

            if (_heldFor <= 0f)
            {
                _progressFader.FadeIn();
            }

            _heldFor += delta;
            _progressFill.fillAmount = Mathf.Clamp01(_heldFor / _holdSeconds);
            if (_heldFor >= _holdSeconds)
            {
                _triggered = true;
                _progressFader.FadeOut();
                _puzzle.ResetScene();
            }
        }

        private bool IsGestureActive()
        {
            // Only real hand tracking: with controllers the SDK drives synthetic hands whose "pinch" is the trigger.
            if ((OVRInput.GetActiveController() & OVRInput.Controller.Hands) == 0)
            {
                return false;
            }

            IHand left = LeftHand;
            IHand right = RightHand;
            if (left == null || right == null || !left.IsTrackedDataValid || !right.IsTrackedDataValid)
            {
                return false;
            }

            if (!left.GetIndexFingerIsPinching() || !right.GetIndexFingerIsPinching())
            {
                return false;
            }

            foreach (Object obj in _handInteractors)
            {
                if (obj is IInteractorView view && view.State == InteractorState.Select)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
