using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 기지 패널의 CanvasGroup만 제어해 View가 비활성화되어 상태 이벤트를 놓치는 문제를 방지한다.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class BaseMenuRootView : MonoBehaviour
    {
        // 같은 GameObject의 CanvasGroup을 캐시한다.
        private CanvasGroup _canvasGroup;

        /// <summary>
        /// Inspector 추가 시 같은 GameObject의 CanvasGroup을 보장한다.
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
        /// 기지 화면 표시 데이터 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            PocUiEvents.BaseMenuChanged += HandlePresentation;
        }

        /// <summary>
        /// 비활성화 시 표시 데이터 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            PocUiEvents.BaseMenuChanged -= HandlePresentation;
        }

        /// <summary>
        /// ViewModel의 표시 여부에 따라 알파와 입력 차단 상태를 동시에 변경한다.
        /// </summary>
        private void HandlePresentation(BaseMenuPresentation presentation)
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
