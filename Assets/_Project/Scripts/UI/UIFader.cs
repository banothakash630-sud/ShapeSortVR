using System.Collections;
using UnityEngine;

namespace ShapeSort.UI
{
    /// <summary>Fades a CanvasGroup in and out (UI fade transitions).</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class UIFader : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float _fadeDuration = 0.35f;
        [SerializeField] private bool _startVisible;

        private CanvasGroup _group;
        private Coroutine _routine;
        private bool _initialized;

        // Lazy so another component's OnEnable can drive this fader before our Awake has run.
        private CanvasGroup Group => _group != null ? _group : (_group = GetComponent<CanvasGroup>());

        public bool IsVisible { get; private set; }

        private void Awake()
        {
            if (!_initialized)
            {
                SetInstant(_startVisible);
            }
        }

        public void FadeIn() => FadeTo(true);

        public void FadeOut() => FadeTo(false);

        /// <summary>Fades in, waits, fades out.</summary>
        public void ShowFor(float seconds)
        {
            Stop();
            _initialized = true;
            IsVisible = true;
            _routine = StartCoroutine(ShowForRoutine(seconds));
        }

        public void SetInstant(bool visible)
        {
            Stop();
            _initialized = true;
            IsVisible = visible;
            Group.alpha = visible ? 1f : 0f;
            Group.interactable = visible;
            Group.blocksRaycasts = visible;
        }

        private void FadeTo(bool visible)
        {
            if (visible == IsVisible && _routine == null)
            {
                return;
            }

            Stop();
            _initialized = true;
            IsVisible = visible;
            _routine = StartCoroutine(FadeRoutine(visible ? 1f : 0f));
        }

        private IEnumerator ShowForRoutine(float seconds)
        {
            yield return FadeRoutine(1f);
            yield return new WaitForSeconds(seconds);
            IsVisible = false;
            yield return FadeRoutine(0f);
            _routine = null;
        }

        private IEnumerator FadeRoutine(float target)
        {
            CanvasGroup group = Group;
            float start = group.alpha;
            group.interactable = target > 0.5f;
            group.blocksRaycasts = target > 0.5f;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / _fadeDuration)
            {
                group.alpha = Mathf.Lerp(start, target, t);
                yield return null;
            }

            group.alpha = target;
            _routine = null;
        }

        private void Stop()
        {
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }
        }
    }
}
