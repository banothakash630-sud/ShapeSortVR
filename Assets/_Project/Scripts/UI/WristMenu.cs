using Oculus.Interaction;
using Oculus.Interaction.Input;
using ShapeSort.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ShapeSort.UI
{
    /// <summary>
    /// Hand menu anchored to the left wrist. It fades in when the left palm turns toward the face and
    /// fades out when it turns away. Buttons: Reset Scene, Restart Task, Toggle Hand Visuals.
    ///
    /// Positioning runs on the SDK's <see cref="IHand.WhenHandUpdated"/> event (once per new hand pose),
    /// not in Update. The palm normal is computed from joint *positions*, so it doesn't depend on the
    /// skeleton's axis convention (OVR vs OpenXR). With controllers the SDK supplies controller-driven
    /// hand poses through the same IHand, so the menu follows either input.
    /// </summary>
    public class WristMenu : MonoBehaviour
    {
        [SerializeField, Interface(typeof(IHand))] private Object _hand;
        [SerializeField] private Transform _head;
        [SerializeField] private Transform _menuRoot;
        [SerializeField] private UIFader _fader;

        [Tooltip("Ray / poke interactable objects for the menu canvas; enabled only while the menu is shown " +
                 "so a hidden menu never blocks rays.")]
        [SerializeField] private GameObject[] _interactionObjects = System.Array.Empty<GameObject>();

        [Header("Actions")]
        [SerializeField] private PuzzleManager _puzzle;
        [SerializeField] private HandVisualToggle _handVisualToggle;
        [SerializeField] private Button _resetSceneButton;
        [SerializeField] private Button _restartTaskButton;
        [SerializeField] private Button _toggleHandsButton;

        [Header("Placement")]
        [Tooltip("Show when dot(palm normal, direction to head) rises above this value...")]
        [SerializeField, Range(0f, 1f)] private float _showThreshold = 0.6f;
        [Tooltip("...and hide when it drops below this one (hysteresis stops flicker).")]
        [SerializeField, Range(0f, 1f)] private float _hideThreshold = 0.35f;
        [SerializeField] private float _palmOffset = 0.06f;
        [SerializeField] private float _towardsHeadOffset = 0.04f;

        private IHand Hand => _hand as IHand;
        private bool _shown;

        private void OnEnable()
        {
            Hand.WhenHandUpdated += HandleHandUpdated;
            _resetSceneButton.onClick.AddListener(_puzzle.ResetScene);
            _restartTaskButton.onClick.AddListener(_puzzle.RestartTask);
            _toggleHandsButton.onClick.AddListener(_handVisualToggle.Toggle);
            ApplyShown(false, instant: true);
        }

        private void OnDisable()
        {
            Hand.WhenHandUpdated -= HandleHandUpdated;
            _resetSceneButton.onClick.RemoveListener(_puzzle.ResetScene);
            _restartTaskButton.onClick.RemoveListener(_puzzle.RestartTask);
            _toggleHandsButton.onClick.RemoveListener(_handVisualToggle.Toggle);
        }

        private void HandleHandUpdated()
        {
            if (!TryGetPalm(out Vector3 palmCenter, out Vector3 palmNormal))
            {
                ApplyShown(false, instant: false);
                return;
            }

            Vector3 toHead = (_head.position - palmCenter).normalized;
            float facing = Vector3.Dot(palmNormal, toHead);
            bool shouldShow = _shown ? facing > _hideThreshold : facing > _showThreshold;
            ApplyShown(shouldShow, instant: false);

            if (_shown)
            {
                Vector3 position = palmCenter + palmNormal * _palmOffset + toHead * _towardsHeadOffset;
                _menuRoot.SetPositionAndRotation(position, Quaternion.LookRotation(position - _head.position, Vector3.up));
            }
        }

        private bool TryGetPalm(out Vector3 center, out Vector3 normal)
        {
            center = default;
            normal = default;
            IHand hand = Hand;
            if (hand == null || !hand.IsTrackedDataValid ||
                !hand.GetJointPose(HandJointId.HandWristRoot, out Pose wrist) ||
                !hand.GetJointPose(HandJointId.HandIndex1, out Pose index) ||
                !hand.GetJointPose(HandJointId.HandMiddle1, out Pose middle) ||
                !hand.GetJointPose(HandJointId.HandPinky1, out Pose pinky))
            {
                return false;
            }

            normal = Vector3.Cross(index.position - wrist.position, pinky.position - wrist.position).normalized;
            if (hand.Handedness == Handedness.Right)
            {
                normal = -normal;
            }
            center = Vector3.Lerp(wrist.position, middle.position, 0.5f);
            return true;
        }

        private void ApplyShown(bool show, bool instant)
        {
            if (show == _shown && !instant)
            {
                return;
            }

            _shown = show;
            foreach (GameObject interaction in _interactionObjects)
            {
                if (interaction != null)
                {
                    interaction.SetActive(show);
                }
            }

            if (instant)
            {
                _fader.SetInstant(show);
            }
            else if (show)
            {
                _fader.FadeIn();
            }
            else
            {
                _fader.FadeOut();
            }
        }
    }
}
