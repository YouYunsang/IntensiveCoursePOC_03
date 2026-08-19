using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 기지 특수 화물 패널 전체의 가시성과 마우스 상호작용을 프레젠테이션으로 제어한다.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class BaseOperationsRootView : MonoBehaviour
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
        /// 특수 화물 프레젠테이션 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            _canvasGroup ??= GetComponent<CanvasGroup>();
            PocUiEvents.BaseOperationsChanged += HandleChanged;
            PocUiEvents.RequestRefresh();
        }

        /// <summary>
        /// 비활성화 시 프레젠테이션 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            PocUiEvents.BaseOperationsChanged -= HandleChanged;
        }

        /// <summary>
        /// 기지 상태에서만 패널을 표시하고 Raycast를 허용한다.
        /// </summary>
        private void HandleChanged(BaseOperationsPresentation presentation)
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
