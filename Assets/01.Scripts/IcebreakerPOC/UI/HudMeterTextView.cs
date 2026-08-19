using UnityEngine;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 연료/선체/화물 중 하나의 현재/최대 숫자 문자열을 표시한다.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public sealed class HudMeterTextView : MonoBehaviour
    {
        [SerializeField, Tooltip("이 Text가 담당하는 HUD 게이지입니다.")]
        private HudMeterType _meterType;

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
        /// 지정한 게이지 종류의 가공된 숫자 문자열을 표시한다.
        /// </summary>
        private void HandlePresentation(ExplorationHudPresentation presentation)
        {
            if (_text == null)
            {
                return;
            }

            _text.text = _meterType switch
            {
                HudMeterType.Fuel => presentation.FuelText,
                HudMeterType.Hull => presentation.HullText,
                HudMeterType.Cargo => presentation.CargoText,
                _ => string.Empty
            };
        }
    }
}
