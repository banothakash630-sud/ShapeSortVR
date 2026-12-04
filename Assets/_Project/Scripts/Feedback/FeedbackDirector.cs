using ShapeSort.Core;
using ShapeSort.Interaction;
using UnityEngine;

namespace ShapeSort.Feedback
{
    /// <summary>
    /// Maps puzzle and shape events to sound and haptics, so gameplay scripts don't know about either.
    /// Hover / Grab / Release / Correct / Wrong / Completion each have their own cue.
    /// </summary>
    public class FeedbackDirector : MonoBehaviour
    {
        [SerializeField] private PuzzleManager _puzzle;
        [SerializeField] private AudioFeedback _audio;
        [SerializeField] private ControllerHaptics _haptics;
        [SerializeField] private Transform _completionAudioPoint;

        private void OnEnable()
        {
            foreach (ShapeItem shape in _puzzle.Shapes)
            {
                shape.Hovered += HandleHovered;
                shape.Grabbed += HandleGrabbed;
                shape.Released += HandleReleased;
            }
            _puzzle.ShapePlaced += HandlePlaced;
            _puzzle.WrongPlacement += HandleWrong;
            _puzzle.Completed += HandleCompleted;
        }

        private void OnDisable()
        {
            foreach (ShapeItem shape in _puzzle.Shapes)
            {
                shape.Hovered -= HandleHovered;
                shape.Grabbed -= HandleGrabbed;
                shape.Released -= HandleReleased;
            }
            _puzzle.ShapePlaced -= HandlePlaced;
            _puzzle.WrongPlacement -= HandleWrong;
            _puzzle.Completed -= HandleCompleted;
        }

        private void HandleHovered(ShapeItem shape) => _audio.Play(Sfx.Hover, shape.transform.position);

        private void HandleGrabbed(ShapeItem shape) => _audio.Play(Sfx.Grab, shape.transform.position);

        private void HandleReleased(ShapeItem shape) => _audio.Play(Sfx.Release, shape.transform.position);

        private void HandlePlaced(ShapeSocket socket, ShapeItem shape)
        {
            _audio.Play(Sfx.PlaceCorrect, socket.transform.position);
            _haptics.PulseLastUsed(0.6f, 0.12f);
        }

        private void HandleWrong(ShapeSocket socket, ShapeItem shape, string message)
        {
            _audio.Play(Sfx.PlaceWrong, socket.transform.position);
            _haptics.PulseLastUsed(1f, 0.25f);
        }

        private void HandleCompleted()
        {
            Vector3 point = _completionAudioPoint != null ? _completionAudioPoint.position : transform.position;
            _audio.Play(Sfx.Complete, point);
        }
    }
}
