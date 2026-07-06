using System;
using UnityEngine;
using UnityEngine.InputSystem;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Systems.Input
{
    /// <summary>
    /// Translates raw touch/mouse swipes — and, in the editor, keyboard input — into
    /// semantic runner intents. Consumers depend only on <see cref="IRunnerInput"/>,
    /// so the control scheme can change without touching gameplay.
    /// </summary>
    public sealed class SwipeInputService : MonoBehaviour, IRunnerInput
    {
        [Tooltip("Minimum pointer travel in pixels before a drag counts as a swipe.")]
        [SerializeField, Min(1f)] private float _minSwipeDistance = 60f;

        public event Action OnMoveLeft;
        public event Action OnMoveRight;
        public event Action OnJump;
        public event Action OnSlide;

        private Vector2 _startPosition;
        private bool _tracking;

        private void Awake() => ServiceLocator.Register<IRunnerInput>(this);
        private void OnDestroy() => ServiceLocator.Unregister<IRunnerInput>();

        private void Update()
        {
            ReadPointer();
            ReadKeyboard();
        }

        private void ReadPointer()
        {
            var pointer = Pointer.current; // unifies touch + mouse
            if (pointer == null)
                return;

            if (pointer.press.wasPressedThisFrame)
            {
                _startPosition = pointer.position.ReadValue();
                _tracking = true;
            }
            else if (_tracking && pointer.press.wasReleasedThisFrame)
            {
                _tracking = false;
                ResolveSwipe(pointer.position.ReadValue() - _startPosition);
            }
        }

        private void ResolveSwipe(Vector2 delta)
        {
            if (delta.sqrMagnitude < _minSwipeDistance * _minSwipeDistance)
                return;

            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            {
                if (delta.x > 0f) OnMoveRight?.Invoke();
                else OnMoveLeft?.Invoke();
            }
            else
            {
                if (delta.y > 0f) OnJump?.Invoke();
                else OnSlide?.Invoke();
            }
        }

        private void ReadKeyboard()
        {
            var k = Keyboard.current; // editor/desktop convenience
            if (k == null)
                return;

            if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) OnMoveLeft?.Invoke();
            if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) OnMoveRight?.Invoke();
            if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) OnJump?.Invoke();
            if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) OnSlide?.Invoke();
        }
    }
}
