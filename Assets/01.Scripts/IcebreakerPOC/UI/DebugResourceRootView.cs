using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 디버그 자원 지급 패널의 표시와 입력 차단 상태만 담당한다.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class DebugResourceRootView : MonoBehaviour
    {
        [SerializeField, Tooltip("같은 GameObject의 CanvasGroup입니다. Reset에서 자동 연결됩니다.")]
        private CanvasGroup _canvasGroup;

        /// <summary>
        /// Inspector 추가 시 같은 GameObject의 CanvasGroup을 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
        }

        /// <summary>
        /// 런타임에서도 같은 GameObject의 CanvasGroup 참조를 보장한다.
        /// </summary>
        private void Awake()
        {
            _canvasGroup ??= GetComponent<CanvasGroup>();
        }

        /// <summary>
        /// 디버그 패널 프레젠테이션 변경을 구독한다.
        /// </summary>
        private void OnEnable()
        {
            PocUiEvents.DebugResourceChanged += HandleChanged;
            PocUiEvents.RequestRefresh();
        }

        /// <summary>
        /// 비활성화 시 디버그 패널 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            PocUiEvents.DebugResourceChanged -= HandleChanged;
        }

        /// <summary>
        /// 패널 표시 여부에 맞춰 알파, 클릭 가능, 레이캐스트 차단을 함께 변경한다.
        /// </summary>
        private void HandleChanged(DebugResourcePresentation presentation)
        {
            if (_canvasGroup == null)
            {
                return;
            }

            _canvasGroup.alpha = presentation.Visible ? 1f : 0f;
            _canvasGroup.interactable = presentation.Visible;
            _canvasGroup.blocksRaycasts = presentation.Visible;
        }
    }
}
