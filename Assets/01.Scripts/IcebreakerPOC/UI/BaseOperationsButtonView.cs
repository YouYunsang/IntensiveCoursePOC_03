using UnityEngine;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 기지 특수 화물 버튼을 프레젠테이션 상태와 연결하고 클릭 의도를 이벤트로 전달한다.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class BaseOperationsButtonView : MonoBehaviour
    {
        [SerializeField, Tooltip("이 버튼이 요청할 특수 화물 패널 동작입니다.")]
        private BaseOperationsAction _action;

        [SerializeField, Tooltip("같은 GameObject의 Button입니다. Reset에서 자동 연결됩니다.")]
        private Button _button;

        /// <summary>
        /// 같은 GameObject의 Button을 Inspector에서 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _button = GetComponent<Button>();
        }

        /// <summary>
        /// 버튼 클릭과 프레젠테이션 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            _button ??= GetComponent<Button>();
            if (_button != null)
            {
                _button.onClick.AddListener(HandleClicked);
            }

            PocUiEvents.BaseOperationsChanged += HandleChanged;
            PocUiEvents.RequestRefresh();
        }

        /// <summary>
        /// 비활성화 시 버튼/UI 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            if (_button != null)
            {
                _button.onClick.RemoveListener(HandleClicked);
            }

            PocUiEvents.BaseOperationsChanged -= HandleChanged;
        }

        /// <summary>
        /// 버튼 클릭을 선택된 기지 특수 화물 동작 요청으로 전달한다.
        /// </summary>
        private void HandleClicked()
        {
            PocUiEvents.RequestBaseOperationsAction(_action);
        }

        /// <summary>
        /// 현재 데이터 개수/선택 상태에 따라 버튼 상호작용 가능 여부를 갱신한다.
        /// </summary>
        private void HandleChanged(BaseOperationsPresentation presentation)
        {
            if (_button == null)
            {
                return;
            }

            _button.interactable = _action switch
            {
                BaseOperationsAction.FrozenPrevious => presentation.CanCycleFrozen,
                BaseOperationsAction.FrozenNext => presentation.CanCycleFrozen,
                BaseOperationsAction.ProcessSelected => presentation.CanProcess,
                BaseOperationsAction.TrophyTypePrevious => presentation.CanCycleTrophyType,
                BaseOperationsAction.TrophyTypeNext => presentation.CanCycleTrophyType,
                BaseOperationsAction.WarehousePrevious => presentation.CanCycleWarehouseCopy,
                BaseOperationsAction.WarehouseNext => presentation.CanCycleWarehouseCopy,
                BaseOperationsAction.SwapDisplay => presentation.CanSwap,
                BaseOperationsAction.SellWarehouse => presentation.CanSell,
                _ => false
            };
        }
    }
}
