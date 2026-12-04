using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShapeSort.UI
{
    /// <summary>Floating message (error / success / info) that fades in, holds, and fades out.</summary>
    public class MessageBanner : MonoBehaviour
    {
        public enum Kind
        {
            Info,
            Success,
            Error
        }

        [SerializeField] private UIFader _fader;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private Image _background;
        [SerializeField, Min(0.5f)] private float _holdSeconds = 2.5f;

        [Header("Colors")]
        [SerializeField] private Color _infoColor = new Color(0.12f, 0.2f, 0.32f, 0.92f);
        [SerializeField] private Color _successColor = new Color(0.1f, 0.45f, 0.2f, 0.92f);
        [SerializeField] private Color _errorColor = new Color(0.65f, 0.1f, 0.1f, 0.95f);

        public void Show(string message, Kind kind)
        {
            _label.text = message;
            _background.color = kind switch
            {
                Kind.Success => _successColor,
                Kind.Error => _errorColor,
                _ => _infoColor
            };
            _fader.ShowFor(_holdSeconds);
        }
    }
}
