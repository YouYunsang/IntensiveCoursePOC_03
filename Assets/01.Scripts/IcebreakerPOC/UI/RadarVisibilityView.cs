using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 레이더 CanvasGroup을 탐험/귀환 중에만 표시한다.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class RadarVisibilityView : MonoBehaviour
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
        /// 탐험 HUD 프레젠테이션 변경을 구독한다.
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
        /// ViewModel이 계산한 레이더 표시 여부를 CanvasGroup에 반영한다.
        /// </summary>
        private void HandlePresentation(ExplorationHudPresentation presentation)
        {
            if (_canvasGroup == null)
            {
                return;
            }

            _canvasGroup.alpha = presentation.RadarVisible ? 1f : 0f;
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;
        }
    }
}
