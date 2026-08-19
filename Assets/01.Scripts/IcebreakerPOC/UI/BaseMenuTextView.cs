using UnityEngine;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 기지 화면의 동적 자원/메시지 문자열 하나를 표시한다.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public sealed class BaseMenuTextView : MonoBehaviour
    {
        public enum Field
        {
            Resources,
            Message
        }

        [SerializeField, Tooltip("이 Text가 표시할 기지 프레젠테이션 항목입니다.")]
        private Field _field;

        // 같은 GameObject의 UI Text를 캐시한다.
        private Text _text;

        /// <summary>
        /// Inspector에서 같은 GameObject의 Text를 캐시한다.
        /// </summary>
        private void Reset()
        {
            _text = GetComponent<Text>();
        }

        /// <summary>
        /// 런타임에서 같은 GameObject의 Text를 캐시한다.
        /// </summary>
        private void Awake()
        {
            _text ??= GetComponent<Text>();
        }

        /// <summary>
        /// 기지 프레젠테이션 변경을 구독한다.
        /// </summary>
        private void OnEnable()
        {
            PocUiEvents.BaseMenuChanged += HandlePresentation;
        }

        /// <summary>
        /// 비활성화 시 기지 프레젠테이션 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            PocUiEvents.BaseMenuChanged -= HandlePresentation;
        }

        /// <summary>
        /// 선택한 필드의 가공 문자열만 Text에 반영한다.
        /// </summary>
        private void HandlePresentation(BaseMenuPresentation presentation)
        {
            if (_text == null)
            {
                return;
            }

            _text.text = _field == Field.Resources ? presentation.ResourcesText : presentation.MessageText;
        }
    }
}
