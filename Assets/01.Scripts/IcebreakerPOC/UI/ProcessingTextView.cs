using UnityEngine;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 작업 세션 프레젠테이션에서 지정 문자열 한 개만 표시한다.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public sealed class ProcessingTextView : MonoBehaviour
    {
        [SerializeField, Tooltip("이 Text가 표시할 작업 정보 종류입니다.")]
        private ProcessingTextField _field;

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
        /// 작업 세션 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            _text ??= GetComponent<Text>();
            PocUiEvents.ProcessingSessionChanged += HandleSessionChanged;
            PocUiEvents.RequestRefresh();
        }

        /// <summary>
        /// 비활성화 시 세션 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            PocUiEvents.ProcessingSessionChanged -= HandleSessionChanged;
        }

        /// <summary>
        /// 지정된 세션 문자열을 같은 GameObject의 Text에 반영한다.
        /// </summary>
        private void HandleSessionChanged(ProcessingSessionPresentation presentation)
        {
            if (_text == null)
            {
                return;
            }

            _text.text = _field switch
            {
                ProcessingTextField.Title => presentation.Title,
                ProcessingTextField.Instruction => presentation.Instruction,
                ProcessingTextField.Progress => presentation.ProgressText,
                ProcessingTextField.Quality => presentation.QualityText,
                _ => string.Empty
            };
        }
    }
}
