using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 탐험용 SpriteRenderer가 기지 UI 위에 남지 않도록 런 상태에 따라 같은 GameObject의 시각 요소만 표시/숨김한다.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class RunVisualVisibility : MonoBehaviour
    {
        [SerializeField, Tooltip("같은 GameObject의 SpriteRenderer입니다. Reset에서 자동 연결됩니다.")]
        private SpriteRenderer _renderer;

        /// <summary>
        /// Inspector에서 같은 GameObject의 SpriteRenderer를 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _renderer = GetComponent<SpriteRenderer>();
        }

        /// <summary>
        /// 자기 Renderer를 캐싱하고 Scene 시작 기본 상태인 기지에서는 선박을 숨긴다.
        /// </summary>
        private void Awake()
        {
            _renderer ??= GetComponent<SpriteRenderer>();
            ApplyVisibility(RunState.AtBase);
        }

        /// <summary>
        /// 런 상태 이벤트를 구독하고 활성화 시 기지 기본 표시 상태를 보장한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.RunStateChanged += HandleRunStateChanged;
            ApplyVisibility(RunState.AtBase);
        }

        /// <summary>
        /// 비활성화 시 런 상태 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.RunStateChanged -= HandleRunStateChanged;
        }

        /// <summary>
        /// 탐험/귀환 중에만 선박 Sprite를 보이고 기지/정산/실패 상태에서는 숨긴다.
        /// </summary>
        private void HandleRunStateChanged(RunState state)
        {
            ApplyVisibility(state);
        }

        /// <summary>
        /// 물리/게임플레이 컴포넌트에는 손대지 않고 SpriteRenderer 표시 여부만 변경한다.
        /// </summary>
        private void ApplyVisibility(RunState state)
        {
            if (_renderer == null)
            {
                return;
            }

            _renderer.enabled = state == RunState.Exploring || state == RunState.Returning;
        }
    }
}
