using UnityEngine;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 디버그 자원 지급 패널의 현재 보유량 또는 마지막 처리 메시지를 표시한다.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public sealed class DebugResourceTextView : MonoBehaviour
    {
        public enum Field
        {
            Inventory,
            Message
        }

        [SerializeField, Tooltip("이 Text가 표시할 디버그 프레젠테이션 항목입니다.")]
        private Field _field;

        // 같은 GameObject의 Text를 캐시한다.
        private Text _text;

        /// <summary>
        /// Inspector 추가 시 같은 GameObject의 Text를 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _text = GetComponent<Text>();
        }

        /// <summary>
        /// 런타임에서도 같은 GameObject의 Text 참조를 보장한다.
        /// </summary>
        private void Awake()
        {
            _text ??= GetComponent<Text>();
        }

        /// <summary>
        /// 디버그 프레젠테이션 변경을 구독한다.
        /// </summary>
        private void OnEnable()
        {
            PocUiEvents.DebugResourceChanged += HandleChanged;
            PocUiEvents.RequestRefresh();
        }

        /// <summary>
        /// 비활성화 시 디버그 프레젠테이션 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            PocUiEvents.DebugResourceChanged -= HandleChanged;
        }

        /// <summary>
        /// 지정 필드의 문자열만 UI Text에 반영한다.
        /// </summary>
        private void HandleChanged(DebugResourcePresentation presentation)
        {
            if (_text == null)
            {
                return;
            }

            _text.text = _field == Field.Inventory ? presentation.InventoryText : presentation.MessageText;
        }
    }
}
