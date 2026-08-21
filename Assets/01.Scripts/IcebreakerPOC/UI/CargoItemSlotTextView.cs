using UnityEngine;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 고정 화물 슬롯의 이름, 개수, 해당 종류 총 무게 중 하나를 표시한다.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public sealed class CargoItemSlotTextView : MonoBehaviour
    {
        public enum Field
        {
            Name,
            Amount,
            TotalWeight
        }

        [SerializeField, Min(0), Tooltip("화물 목록 프레젠테이션에서 표시할 0 기반 슬롯 인덱스입니다.")]
        private int _slotIndex;

        [SerializeField, Tooltip("이 Text가 표시할 화물 항목 정보입니다.")]
        private Field _field;

        [SerializeField, Tooltip("같은 GameObject의 Text입니다. Reset에서 자동 연결됩니다.")]
        private Text _text;

        /// <summary>
        /// Inspector에서 같은 GameObject의 Text를 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _text = GetComponent<Text>();
        }

        /// <summary>
        /// 화물 목록 표시 변경을 구독한다.
        /// </summary>
        private void OnEnable()
        {
            _text ??= GetComponent<Text>();
            PocUiEvents.CargoInventoryChanged += HandlePresentation;
            PocUiEvents.RequestRefresh();
        }

        /// <summary>
        /// 비활성화 시 화물 목록 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            PocUiEvents.CargoInventoryChanged -= HandlePresentation;
        }

        /// <summary>
        /// 지정 슬롯에 데이터가 있으면 선택 필드를 표시하고 빈 슬롯이면 문자열을 지운다.
        /// </summary>
        private void HandlePresentation(CargoInventoryPresentation presentation)
        {
            if (_text == null)
            {
                return;
            }

            if (presentation.Items == null || _slotIndex < 0 || _slotIndex >= presentation.Items.Count)
            {
                _text.text = string.Empty;
                return;
            }

            CargoItemPresentation item = presentation.Items[_slotIndex];
            _text.text = _field switch
            {
                Field.Name => item.DisplayName,
                Field.Amount => $"{item.Amount}개",
                Field.TotalWeight => $"{item.TotalWeight:0.0} kg",
                _ => string.Empty
            };
        }
    }
}
