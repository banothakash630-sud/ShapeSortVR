using UnityEngine;

namespace ShapeSort.Core
{
    /// <summary>
    /// Applies the Quest performance settings once at startup: fixed foveated rendering and a 72 Hz
    /// display. Rendering settings live in Mobile_RPAsset (no HDR, 4x MSAA, no depth/opaque textures,
    /// one realtime light with a 4 m shadow distance). Nothing here runs per frame.
    /// </summary>
    public class QuestPerformanceSettings : MonoBehaviour
    {
        [SerializeField] private OVRManager.FoveatedRenderingLevel _foveation = OVRManager.FoveatedRenderingLevel.High;
        [Tooltip("Let the runtime lower foveation when the GPU has headroom.")]
        [SerializeField] private bool _dynamicFoveation = true;
        [SerializeField] private float _displayFrequency = 72f;

        private void Start()
        {
            if (!OVRManager.isHmdPresent)
            {
                return;
            }

            if (OVRManager.fixedFoveatedRenderingSupported)
            {
                OVRManager.foveatedRenderingLevel = _foveation;
                OVRManager.useDynamicFoveatedRendering = _dynamicFoveation;
            }

            OVRDisplay display = OVRManager.display;
            if (display == null)
            {
                return;
            }

            foreach (float frequency in display.displayFrequenciesAvailable)
            {
                if (Mathf.Approximately(frequency, _displayFrequency))
                {
                    display.displayFrequency = _displayFrequency;
                    break;
                }
            }
        }
    }
}
