using UnityEngine;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 연료/선체/화물 중 하나의 정규화 값을 Image fillAmount로 표시한다.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public sealed class HudMeterFillView : MonoBehaviour
    {
        [SerializeField, Tooltip("이 Fill Image가 담당하는 HUD 게이지입니다.")]
        private HudMeterType _meterType;

        // 같은 GameObject의 Fill Image를 캐시한다.
        private Image _image;

        /// <summary>
        /// Inspector에서 같은 GameObject의 Image를 캐시한다.
        /// </summary>
        private void Reset()
        {
            _image = GetComponent<Image>();
        }

        /// <summary>
        /// 런타임에서 같은 GameObject의 Image를 캐시한다.
        /// </summary>
        private void Awake()
        {
            _image ??= GetComponent<Image>();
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
        /// 지정한 게이지 종류의 정규화 값만 Image fillAmount에 적용한다.
        /// </summary>
        private void HandlePresentation(ExplorationHudPresentation presentation)
        {
            if (_image == null)
            {
                return;
            }

            _image.fillAmount = _meterType switch
            {
                HudMeterType.Fuel => presentation.FuelNormalized,
                HudMeterType.Hull => presentation.HullNormalized,
                HudMeterType.Cargo => presentation.CargoNormalized,
                _ => 0f
            };
        }
    }
}
