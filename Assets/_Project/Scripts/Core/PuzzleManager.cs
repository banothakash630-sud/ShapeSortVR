using System;
using System.Collections;
using ShapeSort.Environment;
using ShapeSort.Interaction;
using UnityEngine;

namespace ShapeSort.Core
{
    /// <summary>
    /// Owns the puzzle state: which sockets are filled, the task timer, completion, and saved progress.
    /// Other systems (UI, audio, haptics) only listen to its events, so they stay decoupled from each other.
    /// </summary>
    public class PuzzleManager : MonoBehaviour
    {
        [SerializeField] private ShapeItem[] _shapes = Array.Empty<ShapeItem>();
        [SerializeField] private ShapeSocket[] _sockets = Array.Empty<ShapeSocket>();
        [SerializeField] private TaskTimer _timer;
        [SerializeField] private DoorController _door;

        [Header("Voice")]
        [SerializeField] private AudioSource _voiceSource;
        [SerializeField] private AudioClip _instructionClip;
        [SerializeField] private AudioClip _completedClip;
        [SerializeField, Min(0f)] private float _instructionDelay = 1.5f;

        [Header("Persistence")]
        [Tooltip("Restore placed shapes and elapsed time from the previous session on launch.")]
        [SerializeField] private bool _restoreSavedProgress = true;

        public event Action TaskStarted;
        public event Action<int> RemainingChanged;
        public event Action<ShapeSocket, ShapeItem> ShapePlaced;
        public event Action<ShapeSocket, ShapeItem, string> WrongPlacement;
        public event Action<string> Notice;
        public event Action Completed;

        public bool IsComplete { get; private set; }
        public int TotalCount => _sockets.Length;
        public TaskTimer Timer => _timer;
        public System.Collections.Generic.IReadOnlyList<ShapeItem> Shapes => _shapes;

        public int RemainingCount
        {
            get
            {
                int remaining = 0;
                foreach (ShapeSocket socket in _sockets)
                {
                    if (!socket.IsOccupied)
                    {
                        remaining++;
                    }
                }
                return remaining;
            }
        }

        private Coroutine _voiceRoutine;

        private void OnEnable()
        {
            foreach (ShapeSocket socket in _sockets)
            {
                socket.Accepted += HandleAccepted;
                socket.Rejected += HandleRejected;
            }
        }

        private void OnDisable()
        {
            foreach (ShapeSocket socket in _sockets)
            {
                socket.Accepted -= HandleAccepted;
                socket.Rejected -= HandleRejected;
            }
        }

        private void Start()
        {
            if (_restoreSavedProgress && ProgressStore.TryLoad(out ProgressData saved) && saved.placedShapes.Count > 0)
            {
                RestoreProgress(saved);
                return;
            }

            BeginTask();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                SaveProgress();
            }
        }

        private void OnApplicationQuit() => SaveProgress();

        #region Public commands (UI buttons, wrist menu, gestures)

        /// <summary>
        /// "Reset Scene": sends every loose (not yet placed) shape back to its start position.
        /// Placed shapes, the timer and saved progress are kept. Useful if a shape rolls out of reach.
        /// </summary>
        public void ResetScene()
        {
            foreach (ShapeItem shape in _shapes)
            {
                if (!shape.IsPlaced && !shape.IsHeld)
                {
                    shape.ResetToStart();
                }
            }

            Notice?.Invoke("Scene reset: loose objects returned to the table.");
        }

        /// <summary>
        /// "Restart Task": starts the whole task over: empties the sockets, closes the door,
        /// resets the timer, clears saved progress and replays the voice instruction.
        /// </summary>
        public void RestartTask()
        {
            ProgressStore.Clear();
            foreach (ShapeSocket socket in _sockets)
            {
                socket.Clear();
            }
            foreach (ShapeItem shape in _shapes)
            {
                shape.ResetToStart();
            }

            _door.Close(instant: true);
            BeginTask();
            Notice?.Invoke("Task restarted.");
        }

        #endregion

        private void BeginTask()
        {
            IsComplete = false;
            _timer.StartTimer();
            RemainingChanged?.Invoke(RemainingCount);
            TaskStarted?.Invoke();
            PlayVoice(_instructionClip, _instructionDelay);
        }

        private void RestoreProgress(ProgressData saved)
        {
            foreach (ShapeType placed in saved.placedShapes)
            {
                ShapeItem shape = Array.Find(_shapes, s => s.Type == placed);
                ShapeSocket socket = Array.Find(_sockets, s => s.Accepts == placed);
                if (shape != null && socket != null && !socket.IsOccupied)
                {
                    socket.FillInstantly(shape);
                }
            }

            RemainingChanged?.Invoke(RemainingCount);
            if (RemainingCount == 0)
            {
                IsComplete = true;
                _timer.SetStopped(saved.elapsedSeconds);
                _door.Open(instant: true);
                Completed?.Invoke();
            }
            else
            {
                _timer.StartTimer(saved.elapsedSeconds);
                TaskStarted?.Invoke();
            }

            Notice?.Invoke($"Progress restored: {TotalCount - RemainingCount} of {TotalCount} placed.");
        }

        private void HandleAccepted(ShapeSocket socket, ShapeItem shape)
        {
            ShapePlaced?.Invoke(socket, shape);
            int remaining = RemainingCount;
            RemainingChanged?.Invoke(remaining);

            if (remaining == 0 && !IsComplete)
            {
                IsComplete = true;
                _timer.StopTimer();
                _door.Open(instant: false);
                PlayVoice(_completedClip, 0.6f);
                Completed?.Invoke();
            }

            SaveProgress();
        }

        private void HandleRejected(ShapeSocket socket, ShapeItem shape)
        {
            string message = socket.IsOccupied
                ? $"That socket is already filled. The {shape.Type} goes back to the table."
                : $"Wrong socket! The {shape.Type} does not fit the {socket.Accepts} socket.";
            WrongPlacement?.Invoke(socket, shape, message);
        }

        private void SaveProgress()
        {
            var data = new ProgressData
            {
                elapsedSeconds = _timer.Elapsed,
                completed = IsComplete
            };
            foreach (ShapeSocket socket in _sockets)
            {
                if (socket.IsOccupied)
                {
                    data.placedShapes.Add(socket.Accepts);
                }
            }

            if (data.placedShapes.Count == 0)
            {
                ProgressStore.Clear();
                return;
            }

            ProgressStore.Save(data);
        }

        private void PlayVoice(AudioClip clip, float delay)
        {
            if (_voiceSource == null || clip == null)
            {
                return;
            }

            if (_voiceRoutine != null)
            {
                StopCoroutine(_voiceRoutine);
            }
            _voiceRoutine = StartCoroutine(VoiceRoutine(clip, delay));
        }

        private IEnumerator VoiceRoutine(AudioClip clip, float delay)
        {
            _voiceSource.Stop();
            yield return new WaitForSeconds(delay);
            _voiceSource.clip = clip;
            _voiceSource.Play();
            _voiceRoutine = null;
        }
    }
}
