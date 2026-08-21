using UnityEngine;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 화물 버리기 팝업의 제목 또는 현재 개수/무게 설명을 표시한다.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public sealed class CargoDropMenuTextView : MonoBehaviour
    {
        public enum Field
        {
            Title,
            Detail
        }

        [SerializeField, Tooltip("이 Text가 표시할 버리기 메뉴 문자열 종류입니다.")]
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
        /// 버리기 메뉴 표시 변경을 구독한다.
        /// </summary>
        private void OnEnable()
        {
            _text ??= GetComponent<Text>();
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
        /// 선택한 필드에 해당하는 문자열을 UI에 반영한다.
        /// </summary>
        private void HandlePresentation(CargoDropMenuPresentation presentation)
        {
            if (_text == null)
            {
                return;
            }

            _text.text = _field == Field.Title ? presentation.TitleText : presentation.DetailText;
        }
    }
}
