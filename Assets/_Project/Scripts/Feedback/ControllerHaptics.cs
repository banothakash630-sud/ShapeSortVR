using System.Collections;
using System.Collections.Generic;
using Oculus.Interaction;
using UnityEngine;

namespace ShapeSort.Feedback
{
    /// <summary>
    /// Controller vibration for interactions. Subscribes to the state changes of the controller
    /// interactors on the Meta interaction rig (grab, distance grab, ray, poke):
    /// light tick on hover, firmer pulse on select. Puzzle events call <see cref="PulseLastUsed"/>.
    /// Hand tracking has no actuator, so pulses are simply ignored while hands are in use.
    /// </summary>
    public class ControllerHaptics : MonoBehaviour
    {
        [SerializeField, Interface(typeof(IInteractorView))]
        private List<Object> _leftInteractors = new List<Object>();

        [SerializeField, Interface(typeof(IInteractorView))]
        private List<Object> _rightInteractors = new List<Object>();

        [Header("Hover")]
        [SerializeField, Range(0f, 1f)] private float _hoverAmplitude = 0.15f;
        [SerializeField, Min(0f)] private float _hoverDuration = 0.03f;

        [Header("Select")]
        [SerializeField, Range(0f, 1f)] private float _selectAmplitude = 0.45f;
        [SerializeField, Min(0f)] private float _selectDuration = 0.07f;

        /// <summary>The controller that most recently grabbed or released something.</summary>
        public OVRInput.Controller LastUsedController { get; private set; } = OVRInput.Controller.RTouch;

        private readonly List<(IInteractorView view, System.Action<InteractorStateChangeArgs> handler)> _subscriptions =
            new List<(IInteractorView, System.Action<InteractorStateChangeArgs>)>();
        private readonly Dictionary<OVRInput.Controller, Coroutine> _stopRoutines = new Dictionary<OVRInput.Controller, Coroutine>();

        private void OnEnable()
        {
            Subscribe(_leftInteractors, OVRInput.Controller.LTouch);
            Subscribe(_rightInteractors, OVRInput.Controller.RTouch);
        }

        private void OnDisable()
        {
            foreach (var (view, handler) in _subscriptions)
            {
                view.WhenStateChanged -= handler;
            }
            _subscriptions.Clear();

            OVRInput.SetControllerVibration(0f, 0f, OVRInput.Controller.LTouch);
            OVRInput.SetControllerVibration(0f, 0f, OVRInput.Controller.RTouch);
            _stopRoutines.Clear();
        }

        public void Pulse(OVRInput.Controller controller, float amplitude, float duration)
        {
            OVRInput.SetControllerVibration(1f, amplitude, controller);
            if (_stopRoutines.TryGetValue(controller, out Coroutine running) && running != null)
            {
                StopCoroutine(running);
            }
            _stopRoutines[controller] = StartCoroutine(StopAfter(controller, duration));
        }

        public void PulseLastUsed(float amplitude, float duration) => Pulse(LastUsedController, amplitude, duration);

        private void Subscribe(List<Object> interactors, OVRInput.Controller controller)
        {
            foreach (Object obj in interactors)
            {
                if (obj is IInteractorView view)
                {
                    System.Action<InteractorStateChangeArgs> handler = args => HandleStateChanged(controller, args);
                    view.WhenStateChanged += handler;
                    _subscriptions.Add((view, handler));
                }
            }
        }

        private void HandleStateChanged(OVRInput.Controller controller, InteractorStateChangeArgs args)
        {
            if (args.NewState == InteractorState.Select)
            {
                LastUsedController = controller;
                Pulse(controller, _selectAmplitude, _selectDuration);
            }
            else if (args.PreviousState == InteractorState.Select)
            {
                LastUsedController = controller;
            }
            else if (args.NewState == InteractorState.Hover && args.PreviousState == InteractorState.Normal)
            {
                Pulse(controller, _hoverAmplitude, _hoverDuration);
            }
        }

        private IEnumerator StopAfter(OVRInput.Controller controller, float duration)
        {
            yield return new WaitForSeconds(duration);
            OVRInput.SetControllerVibration(0f, 0f, controller);
            _stopRoutines[controller] = null;
        }
    }
}
