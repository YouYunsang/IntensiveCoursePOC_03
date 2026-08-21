using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 화물 버리기 모달의 표시와 Raycast 차단 상태만 관리한다.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class CargoDropMenuRootView : MonoBehaviour
    {
        [SerializeField, Tooltip("같은 GameObject의 CanvasGroup입니다. Reset에서 자동 연결됩니다.")]
        private CanvasGroup _canvasGroup;

        /// <summary>
        /// Inspector에서 같은 GameObject의 CanvasGroup을 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
        }

        /// <summary>
        /// 버리기 메뉴 표시 변경을 구독한다.
        /// </summary>
        private void OnEnable()
        {
            _canvasGroup ??= GetComponent<CanvasGroup>();
            PocUiEvents.CargoDropMenuChanged += HandlePresentation;
            PocUiEvents.RequestRefresh();
        }

        /// <summary>
        /// 비활성화 시 메뉴 표시 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            PocUiEvents.CargoDropMenuChanged -= HandlePresentation;
        }

        /// <summary>
        /// 메뉴 표시 여부에 맞춰 알파, 입력, Raycast 차단을 함께 변경한다.
        /// </summary>
        private void HandlePresentation(CargoDropMenuPresentation presentation)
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
