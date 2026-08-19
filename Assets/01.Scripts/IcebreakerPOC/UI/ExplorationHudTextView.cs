using UnityEngine;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 탐험 HUD의 상태/화물 내용/시스템 메시지 중 하나의 가공 문자열을 표시한다.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public sealed class ExplorationHudTextView : MonoBehaviour
    {
        [SerializeField, Tooltip("이 Text가 표시할 탐험 HUD 문자열 종류입니다.")]
        private ExplorationHudTextField _field;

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
        /// 선택한 탐험 HUD 필드의 문자열만 표시한다.
        /// </summary>
        private void HandlePresentation(ExplorationHudPresentation presentation)
        {
            if (_text == null)
            {
                return;
            }

            _text.text = _field switch
            {
                ExplorationHudTextField.State => presentation.StateText,
                ExplorationHudTextField.CargoContents => presentation.CargoContentsText,
                ExplorationHudTextField.Message => presentation.MessageText,
                _ => string.Empty
            };
        }
    }
}
