using Oculus.Interaction;
using UnityEngine;

namespace ShapeSort.UI
{
    /// <summary>
    /// Shows or hides the tracked-hand meshes (Interaction SDK <see cref="HandVisual"/>). Interaction keeps
    /// working while they're hidden; only the rendering is switched off.
    /// </summary>
    public class HandVisualToggle : MonoBehaviour
    {
        [SerializeField] private HandVisual[] _handVisuals = System.Array.Empty<HandVisual>();
        [SerializeField] private TMPro.TMP_Text _label;

        public bool HandsVisible { get; private set; } = true;

        private void Start() => RefreshLabel();

        public void Toggle()
        {
            HandsVisible = !HandsVisible;
            foreach (HandVisual visual in _handVisuals)
            {
                if (visual != null)
                {
                    visual.ForceOffVisibility = !HandsVisible;
                }
            }
            RefreshLabel();
        }

        private void RefreshLabel()
        {
            if (_label != null)
            {
                _label.text = HandsVisible ? "Hide Hand Visuals" : "Show Hand Visuals";
            }
        }
    }
}
