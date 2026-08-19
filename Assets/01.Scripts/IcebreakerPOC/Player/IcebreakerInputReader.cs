using UnityEngine;
using UnityEngine.InputSystem;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// Update에서만 플레이어 이동 입력을 읽고 나머지 컴포넌트에 값으로 제공한다.
    /// </summary>
    public sealed class IcebreakerInputReader : MonoBehaviour
    {
        [SerializeField, Tooltip("선택 사항입니다. 지정하면 Input System의 Move 액션을 사용하고, 비어 있으면 WASD/방향키를 직접 읽습니다.")]
        private InputActionReference _moveAction;

        public Vector2 MoveInput { get; private set; }

        /// <summary>
        /// 지정된 InputAction을 활성화한다.
        /// </summary>
        private void OnEnable()
        {
            _moveAction?.action.Enable();
        }

        /// <summary>
        /// 비활성화 시 InputAction을 해제하고 입력값을 초기화한다.
        /// </summary>
        private void OnDisable()
        {
            _moveAction?.action.Disable();
            MoveInput = Vector2.zero;
        }

        /// <summary>
        /// 프레임마다 이동 입력을 읽는다.
        /// </summary>
        private void Update()
        {
            if (_moveAction != null)
            {
                MoveInput = Vector2.ClampMagnitude(_moveAction.action.ReadValue<Vector2>(), 1f);
                return;
            }

            MoveInput = ReadKeyboardFallback();
        }

        /// <summary>
        /// 별도 액션 연결 없이도 WASD와 방향키가 동일하게 동작하도록 입력을 구성한다.
        /// </summary>
        private static Vector2 ReadKeyboardFallback()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return Vector2.zero;
            }

            float horizontal = 0f;
            float vertical = 0f;

            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
            {
                horizontal -= 1f;
            }

            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
            {
                horizontal += 1f;
            }

            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
            {
                vertical -= 1f;
            }

            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
            {
                vertical += 1f;
            }

            return Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1f);
        }
    }
}
