using System;
using System.Collections;
using UnityEngine;

namespace ShapeSort.Core
{
    /// <summary>
    /// Elapsed-time counter for the task. Ticks once per second from a coroutine
    /// instead of polling in Update, so it costs nothing between ticks.
    /// </summary>
    public class TaskTimer : MonoBehaviour
    {
        private static readonly WaitForSecondsRealtime OneSecond = new WaitForSecondsRealtime(1f);

        /// <summary>Raised once per second while running, and on start/stop/reset. Argument = elapsed seconds.</summary>
        public event Action<float> Ticked;

        private Coroutine _tickRoutine;
        private float _startTime;
        private float _stoppedElapsed;

        public bool IsRunning => _tickRoutine != null;

        public float Elapsed => IsRunning ? Time.realtimeSinceStartup - _startTime : _stoppedElapsed;

        /// <summary>Starts (or restarts) the timer, optionally resuming from an earlier elapsed value.</summary>
        public void StartTimer(float alreadyElapsed = 0f)
        {
            StopRoutine();
            _startTime = Time.realtimeSinceStartup - alreadyElapsed;
            _tickRoutine = StartCoroutine(TickRoutine());
            Ticked?.Invoke(Elapsed);
        }

        /// <summary>Freezes the timer at its current value.</summary>
        public void StopTimer()
        {
            if (!IsRunning)
            {
                return;
            }

            _stoppedElapsed = Elapsed;
            StopRoutine();
            Ticked?.Invoke(_stoppedElapsed);
        }

        /// <summary>Shows a fixed value without running (used when restoring a completed session).</summary>
        public void SetStopped(float elapsed)
        {
            StopRoutine();
            _stoppedElapsed = elapsed;
            Ticked?.Invoke(elapsed);
        }

        public static string Format(float seconds)
        {
            int total = Mathf.FloorToInt(seconds);
            return $"{total / 60:00}:{total % 60:00}";
        }

        private IEnumerator TickRoutine()
        {
            while (true)
            {
                yield return OneSecond;
                Ticked?.Invoke(Elapsed);
            }
        }

        private void StopRoutine()
        {
            if (_tickRoutine != null)
            {
                StopCoroutine(_tickRoutine);
                _tickRoutine = null;
            }
        }

        private void OnDisable()
        {
            if (IsRunning)
            {
                _stoppedElapsed = Elapsed;
            }
            StopRoutine();
        }
    }
}
