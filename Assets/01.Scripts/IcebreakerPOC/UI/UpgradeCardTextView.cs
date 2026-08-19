using UnityEngine;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 특정 업그레이드 카드의 제목/레벨/효과/비용 문자열 하나만 표시한다.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public sealed class UpgradeCardTextView : MonoBehaviour
    {
        [SerializeField, Tooltip("이 Text가 담당하는 업그레이드 종류입니다.")]
        private UpgradeType _type;

        [SerializeField, Tooltip("이 Text가 표시할 카드 프레젠테이션 필드입니다.")]
        private UpgradeCardTextField _field;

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
        /// 업그레이드 카드 프레젠테이션 변경을 구독한다.
        /// </summary>
        private void OnEnable()
        {
            PocUiEvents.UpgradeCardChanged += HandlePresentation;
        }

        /// <summary>
        /// 비활성화 시 카드 프레젠테이션 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            PocUiEvents.UpgradeCardChanged -= HandlePresentation;
        }

        /// <summary>
        /// 자신의 업그레이드 종류와 일치하는 카드 데이터의 지정 필드만 표시한다.
        /// </summary>
        private void HandlePresentation(UpgradeCardPresentation presentation)
        {
            if (_text == null || presentation.Type != _type)
            {
                return;
            }

            _text.text = _field switch
            {
                UpgradeCardTextField.Title => presentation.Title,
                UpgradeCardTextField.Level => presentation.LevelText,
                UpgradeCardTextField.Effect => presentation.EffectText,
                UpgradeCardTextField.Cost => presentation.CostText,
                _ => string.Empty
            };
        }
    }
}
