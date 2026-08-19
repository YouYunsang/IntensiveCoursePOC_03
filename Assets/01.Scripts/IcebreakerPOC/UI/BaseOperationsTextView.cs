using UnityEngine;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 기지 특수 화물 프레젠테이션에서 지정 문자열 하나만 표시하는 단순 View다.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public sealed class BaseOperationsTextView : MonoBehaviour
    {
        [SerializeField, Tooltip("이 Text가 표시할 특수 화물 패널 필드입니다.")]
        private BaseOperationsTextField _field;

        [SerializeField, Tooltip("같은 GameObject의 Text입니다. Reset에서 자동 연결됩니다.")]
        private Text _text;

        /// <summary>
        /// 같은 GameObject의 Text를 Inspector에서 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _text = GetComponent<Text>();
        }

        /// <summary>
        /// 런타임 안전을 위해 자기 Text만 보완하고 UI 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            _text ??= GetComponent<Text>();
            PocUiEvents.BaseOperationsChanged += HandleChanged;
            PocUiEvents.RequestRefresh();
        }

        /// <summary>
        /// 비활성화 시 UI 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            PocUiEvents.BaseOperationsChanged -= HandleChanged;
        }

        /// <summary>
        /// 프레젠테이션에서 선택된 문자열만 Text에 반영한다.
        /// </summary>
        private void HandleChanged(BaseOperationsPresentation presentation)
        {
            if (_text == null)
            {
                return;
            }

            _text.text = _field switch
            {
                BaseOperationsTextField.Gold => presentation.GoldText,
                BaseOperationsTextField.FrozenCargo => presentation.FrozenCargoText,
                BaseOperationsTextField.Display => presentation.DisplayText,
                BaseOperationsTextField.Warehouse => presentation.WarehouseText,
                _ => string.Empty
            };
        }
    }
}
