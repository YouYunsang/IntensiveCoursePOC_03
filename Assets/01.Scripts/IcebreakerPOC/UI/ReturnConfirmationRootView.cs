using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 귀환 확인 팝업의 표시와 입력 차단을 CanvasGroup으로 제어한다.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class ReturnConfirmationRootView : MonoBehaviour
    {
        // 같은 GameObject의 CanvasGroup을 캐시한다.
        private CanvasGroup _canvasGroup;

        /// <summary>
        /// Inspector에서 같은 GameObject의 CanvasGroup을 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
        }

        /// <summary>
        /// 런타임에서 같은 GameObject의 CanvasGroup을 캐시한다.
        /// </summary>
        private void Awake()
        {
            _canvasGroup ??= GetComponent<CanvasGroup>();
        }

        /// <summary>
        /// 귀환 확인 팝업 프레젠테이션 이벤트를 구독하고 최신 상태를 요청한다.
        /// </summary>
        private void OnEnable()
        {
            PocUiEvents.ReturnConfirmationChanged += HandleChanged;
            PocUiEvents.RequestRefresh();
        }

        /// <summary>
        /// 비활성화 시 팝업 프레젠테이션 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            PocUiEvents.ReturnConfirmationChanged -= HandleChanged;
        }

        /// <summary>
        /// 표시 여부에 따라 팝업과 마우스 입력 차단 상태를 함께 갱신한다.
        /// </summary>
        private void HandleChanged(ReturnConfirmationPresentation presentation)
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
