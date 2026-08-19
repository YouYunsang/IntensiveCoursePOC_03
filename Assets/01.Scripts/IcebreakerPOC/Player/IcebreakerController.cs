using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 플레이어 대표 컴포넌트로 입력을 받아 하위 기능을 조율하고 현재 포즈 이벤트를 발행한다.
    /// </summary>
    public sealed class IcebreakerController : MonoBehaviour
    {
        [SerializeField, Tooltip("같은 GameObject의 입력 컴포넌트입니다. Reset에서 자동 연결됩니다.")]
        private IcebreakerInputReader _inputReader;

        [SerializeField, Tooltip("같은 GameObject의 이동 컴포넌트입니다. Reset에서 자동 연결됩니다.")]
        private IcebreakerMovement _movement;

        /// <summary>
        /// Inspector에서 같은 GameObject의 필수 컴포넌트를 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _inputReader = GetComponent<IcebreakerInputReader>();
            _movement = GetComponent<IcebreakerMovement>();
        }

        /// <summary>
        /// 런타임 안전을 위해 누락된 자기 컴포넌트 참조만 보완한다.
        /// </summary>
        private void Awake()
        {
            _inputReader ??= GetComponent<IcebreakerInputReader>();
            _movement ??= GetComponent<IcebreakerMovement>();
        }

        /// <summary>
        /// Update에서 입력을 하위 이동 모듈에 전달하고 다른 GameObject에는 이벤트로 포즈만 제공한다.
        /// </summary>
        private void Update()
        {
            Vector2 input = _inputReader != null ? _inputReader.MoveInput : Vector2.zero;
            _movement?.SetMoveInput(input);
            GameplayEvents.RaiseShipPoseChanged(transform.position, transform.up);
        }
    }
}
