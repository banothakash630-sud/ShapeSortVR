using UnityEngine;

namespace ShapeSort.Environment
{
    /// <summary>
    /// Drives the door's Animator ("IsOpen" bool -> DoorOpen clip) and plays the door sound.
    /// </summary>
    public class DoorController : MonoBehaviour
    {
        private static readonly int IsOpenParam = Animator.StringToHash("IsOpen");
        private static readonly int OpenStateHash = Animator.StringToHash("DoorOpen");
        private static readonly int ClosedStateHash = Animator.StringToHash("DoorClosed");

        [SerializeField] private Animator _animator;
        [SerializeField] private AudioSource _audioSource;

        public bool IsOpen { get; private set; }

        public void Open(bool instant)
        {
            IsOpen = true;
            _animator.SetBool(IsOpenParam, true);
            if (instant)
            {
                _animator.Play(OpenStateHash, 0, 1f);
            }
            else if (_audioSource != null)
            {
                _audioSource.Play();
            }
        }

        public void Close(bool instant)
        {
            IsOpen = false;
            _animator.SetBool(IsOpenParam, false);
            if (instant)
            {
                _animator.Play(ClosedStateHash, 0, 1f);
            }
        }
    }
}
