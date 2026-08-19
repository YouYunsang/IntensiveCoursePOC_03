using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 해동/드릴 오버레이 전체의 표시와 입력 차단 상태를 세션 프레젠테이션으로 제어한다.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class ProcessingRootView : MonoBehaviour
    {
        [SerializeField, Tooltip("같은 GameObject의 CanvasGroup입니다. Reset에서 자동 연결됩니다.")]
        private CanvasGroup _canvasGroup;

        /// <summary>
        /// 같은 GameObject의 CanvasGroup을 Inspector에서 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
        }

        /// <summary>
        /// 세션 표시 이벤트를 구독하고 최신 상태 재발행을 요청한다.
        /// </summary>
        private void OnEnable()
        {
            _canvasGroup ??= GetComponent<CanvasGroup>();
            PocUiEvents.ProcessingSessionChanged += HandleSessionChanged;
            PocUiEvents.RequestRefresh();
        }

        /// <summary>
        /// 비활성화 시 세션 표시 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            PocUiEvents.ProcessingSessionChanged -= HandleSessionChanged;
        }

        /// <summary>
        /// 작업 중에만 오버레이를 보이고 마우스 Raycast를 독점하도록 한다.
        /// </summary>
        private void HandleSessionChanged(ProcessingSessionPresentation presentation)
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
