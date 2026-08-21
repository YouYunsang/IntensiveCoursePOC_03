using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 탐험 HUD 루트의 CanvasGroup을 런 상태에 맞춰 표시/입력 차단한다.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class ExplorationHudRootView : MonoBehaviour
    {
        // 같은 GameObject의 CanvasGroup을 캐시한다.
        private CanvasGroup _canvasGroup;

        /// <summary>
        /// Inspector에서 같은 GameObject의 CanvasGroup을 캐시한다.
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
        /// 탐험 HUD 프레젠테이션 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            PocUiEvents.ExplorationHudChanged += HandlePresentation;
        }

        /// <summary>
        /// 비활성화 시 HUD 프레젠테이션 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            PocUiEvents.ExplorationHudChanged -= HandlePresentation;
        }

        /// <summary>
        /// 탐험/귀환 상태에서만 HUD가 보이도록 CanvasGroup을 변경한다.
        /// </summary>
        private void HandlePresentation(ExplorationHudPresentation presentation)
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
