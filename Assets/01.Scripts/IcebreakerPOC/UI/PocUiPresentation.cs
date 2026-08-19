using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 기지 화면 전체가 소비하는 가공된 표시 데이터를 전달한다.
    /// </summary>
    public readonly struct BaseMenuPresentation
    {
        /// <summary>
        /// 기지 화면에 필요한 표시 값을 불변 데이터로 구성한다.
        /// </summary>
        public BaseMenuPresentation(bool visible, bool canDepart, string resourcesText, string messageText)
        {
            Visible = visible;
            CanDepart = canDepart;
            ResourcesText = resourcesText;
            MessageText = messageText;
        }

        public bool Visible { get; }
        public bool CanDepart { get; }
        public string ResourcesText { get; }
        public string MessageText { get; }
    }

    /// <summary>
    /// 업그레이드 카드 한 장이 소비하는 표시 데이터를 전달한다.
    /// </summary>
    public readonly struct UpgradeCardPresentation
    {
        /// <summary>
        /// 업그레이드 카드 표시 값을 불변 데이터로 구성한다.
        /// </summary>
        public UpgradeCardPresentation(
            UpgradeType type,
            string title,
            string levelText,
            string effectText,
            string costText,
            string buttonText,
            bool canPurchase,
            bool isMaxLevel)
        {
            Type = type;
            Title = title;
            LevelText = levelText;
            EffectText = effectText;
            CostText = costText;
            ButtonText = buttonText;
            CanPurchase = canPurchase;
            IsMaxLevel = isMaxLevel;
        }

        public UpgradeType Type { get; }
        public string Title { get; }
        public string LevelText { get; }
        public string EffectText { get; }
        public string CostText { get; }
        public string ButtonText { get; }
        public bool CanPurchase { get; }
        public bool IsMaxLevel { get; }
    }

    /// <summary>
    /// 탐험 HUD가 소비하는 현재 런 표시 데이터를 전달한다.
    /// </summary>
    public readonly struct ExplorationHudPresentation
    {
        /// <summary>
        /// 탐험 HUD 표시 값을 불변 데이터로 구성한다.
        /// </summary>
        public ExplorationHudPresentation(
            bool visible,
            bool radarVisible,
            string stateText,
            float fuelNormalized,
            string fuelText,
            float hullNormalized,
            string hullText,
            float cargoNormalized,
            string cargoText,
            string cargoContentsText,
            string messageText)
        {
            Visible = visible;
            RadarVisible = radarVisible;
            StateText = stateText;
            FuelNormalized = Mathf.Clamp01(fuelNormalized);
            FuelText = fuelText;
            HullNormalized = Mathf.Clamp01(hullNormalized);
            HullText = hullText;
            CargoNormalized = Mathf.Clamp01(cargoNormalized);
            CargoText = cargoText;
            CargoContentsText = cargoContentsText;
            MessageText = messageText;
        }

        public bool Visible { get; }
        public bool RadarVisible { get; }
        public string StateText { get; }
        public float FuelNormalized { get; }
        public string FuelText { get; }
        public float HullNormalized { get; }
        public string HullText { get; }
        public float CargoNormalized { get; }
        public string CargoText { get; }
        public string CargoContentsText { get; }
        public string MessageText { get; }
    }

    /// <summary>
    /// 업그레이드 카드의 어떤 문자열을 표시할지 View에서 지정한다.
    /// </summary>
    public enum UpgradeCardTextField
    {
        Title,
        Level,
        Effect,
        Cost
    }

    /// <summary>
    /// 탐험 HUD 숫자 게이지 종류를 지정한다.
    /// </summary>
    public enum HudMeterType
    {
        Fuel,
        Hull,
        Cargo
    }

    /// <summary>
    /// 탐험 HUD 일반 문자열 종류를 지정한다.
    /// </summary>
    public enum ExplorationHudTextField
    {
        State,
        CargoContents,
        Message
    }
}
