using ShapeSort.Core;
using ShapeSort.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShapeSort.UI
{
    /// <summary>
    /// Floating world-space dashboard: objects remaining, timer, status line, Reset and Restart buttons,
    /// plus the error banner and the "Task Completed" panel. Fully event-driven.
    /// </summary>
    public class DashboardUI : MonoBehaviour
    {
        [SerializeField] private PuzzleManager _puzzle;

        [Header("Readouts")]
        [SerializeField] private TMP_Text _remainingText;
        [SerializeField] private TMP_Text _timerText;
        [SerializeField] private TMP_Text _statusText;

        [Header("Buttons")]
        [SerializeField] private Button _resetButton;
        [SerializeField] private Button _restartButton;

        [Header("Messages")]
        [SerializeField] private MessageBanner _banner;
        [SerializeField] private UIFader _completedPanel;
        [SerializeField] private TMP_Text _completedTimeText;

        private void OnEnable()
        {
            _puzzle.RemainingChanged += HandleRemainingChanged;
            _puzzle.Timer.Ticked += HandleTick;
            _puzzle.ShapePlaced += HandlePlaced;
            _puzzle.WrongPlacement += HandleWrong;
            _puzzle.Notice += HandleNotice;
            _puzzle.Completed += HandleCompleted;
            _puzzle.TaskStarted += HandleTaskStarted;
            _resetButton.onClick.AddListener(_puzzle.ResetScene);
            _restartButton.onClick.AddListener(_puzzle.RestartTask);
        }

        private void OnDisable()
        {
            _puzzle.RemainingChanged -= HandleRemainingChanged;
            _puzzle.Timer.Ticked -= HandleTick;
            _puzzle.ShapePlaced -= HandlePlaced;
            _puzzle.WrongPlacement -= HandleWrong;
            _puzzle.Notice -= HandleNotice;
            _puzzle.Completed -= HandleCompleted;
            _puzzle.TaskStarted -= HandleTaskStarted;
            _resetButton.onClick.RemoveListener(_puzzle.ResetScene);
            _restartButton.onClick.RemoveListener(_puzzle.RestartTask);
        }

        private void HandleRemainingChanged(int remaining)
        {
            _remainingText.text = $"{remaining} / {_puzzle.TotalCount}";
        }

        private void HandleTick(float elapsed)
        {
            _timerText.text = TaskTimer.Format(elapsed);
        }

        private void HandleTaskStarted()
        {
            _completedPanel.FadeOut();
            _statusText.text = "Place each shape in its matching socket.";
        }

        private void HandlePlaced(ShapeSocket socket, ShapeItem shape)
        {
            _statusText.text = $"{shape.Type} placed correctly!";
            _banner.Show($"Correct! {shape.Type} placed.", MessageBanner.Kind.Success);
        }

        private void HandleWrong(ShapeSocket socket, ShapeItem shape, string message)
        {
            _statusText.text = message;
            _banner.Show(message, MessageBanner.Kind.Error);
        }

        private void HandleNotice(string message)
        {
            _statusText.text = message;
        }

        private void HandleCompleted()
        {
            _statusText.text = "All shapes placed. The door is open!";
            _completedTimeText.text = $"Time: {TaskTimer.Format(_puzzle.Timer.Elapsed)}";
            _completedPanel.FadeIn();
        }
    }
}
