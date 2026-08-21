using UnityEngine;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 화물 버리기 팝업 버튼 상태를 프레젠테이션에 맞추고 클릭 의도를 ViewModel로 전달한다.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class CargoDropMenuButtonView : MonoBehaviour
    {
        [SerializeField, Tooltip("이 버튼이 요청할 화물 버리기 동작입니다.")]
        private CargoDropAction _action;

        [SerializeField, Tooltip("같은 GameObject의 Button입니다. Reset에서 자동 연결됩니다.")]
        private Button _button;

        /// <summary>
        /// Inspector에서 같은 GameObject의 Button을 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _button = GetComponent<Button>();
        }

        /// <summary>
        /// 버튼 클릭과 버리기 메뉴 상태 변경을 구독한다.
        /// </summary>
        private void OnEnable()
        {
            _button ??= GetComponent<Button>();
            _button?.onClick.AddListener(HandleClicked);
            PocUiEvents.CargoDropMenuChanged += HandlePresentation;
            PocUiEvents.RequestRefresh();
        }

        /// <summary>
        /// 비활성화 시 등록한 콜백을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            _button?.onClick.RemoveListener(HandleClicked);
            PocUiEvents.CargoDropMenuChanged -= HandlePresentation;
        }

        /// <summary>
        /// 선택 화물의 종류/수량에 따라 각 버리기 버튼의 클릭 가능 여부를 갱신한다.
        /// </summary>
        private void HandlePresentation(CargoDropMenuPresentation presentation)
        {
            if (_button == null)
            {
                return;
            }

            _button.interactable = _action switch
            {
                CargoDropAction.DropOne => presentation.Visible && presentation.CanDropOne,
                CargoDropAction.DropTen => presentation.Visible && presentation.CanDropTen,
                CargoDropAction.DropAll => presentation.Visible && presentation.CanDropAll,
                CargoDropAction.Cancel => presentation.Visible,
                _ => false
            };
        }

        /// <summary>
        /// 클릭한 버리기 동작을 UI 이벤트로 전달한다.
        /// </summary>
        private void HandleClicked()
        {
            PocUiEvents.RequestCargoDropAction(_action);
        }
    }
}
