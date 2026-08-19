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

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 기지 특수 화물/전리품 패널이 소비하는 표시 데이터를 전달한다.
    /// </summary>
    public readonly struct BaseOperationsPresentation
    {
        /// <summary>특수 화물 패널의 모든 문자열과 버튼 상태를 불변 값으로 구성한다.</summary>
        public BaseOperationsPresentation(
            bool visible,
            string goldText,
            string frozenCargoText,
            string displayText,
            string warehouseText,
            bool canCycleFrozen,
            bool canProcess,
            bool canCycleTrophyType,
            bool canCycleWarehouseCopy,
            bool canSwap,
            bool canSell)
        {
            Visible = visible;
            GoldText = goldText;
            FrozenCargoText = frozenCargoText;
            DisplayText = displayText;
            WarehouseText = warehouseText;
            CanCycleFrozen = canCycleFrozen;
            CanProcess = canProcess;
            CanCycleTrophyType = canCycleTrophyType;
            CanCycleWarehouseCopy = canCycleWarehouseCopy;
            CanSwap = canSwap;
            CanSell = canSell;
        }

        public bool Visible { get; }
        public string GoldText { get; }
        public string FrozenCargoText { get; }
        public string DisplayText { get; }
        public string WarehouseText { get; }
        public bool CanCycleFrozen { get; }
        public bool CanProcess { get; }
        public bool CanCycleTrophyType { get; }
        public bool CanCycleWarehouseCopy { get; }
        public bool CanSwap { get; }
        public bool CanSell { get; }
    }

    /// <summary>
    /// 기지 수작업 스테이션 전체 상태를 View에 전달한다.
    /// </summary>
    public readonly struct ProcessingSessionPresentation
    {
        /// <summary>해동/드릴 세션의 표시 값을 불변 데이터로 구성한다.</summary>
        public ProcessingSessionPresentation(
            bool visible,
            BaseProcessingMode mode,
            string title,
            string instruction,
            string progressText,
            string qualityText,
            int columns,
            int rows,
            Color subjectColor)
        {
            Visible = visible;
            Mode = mode;
            Title = title;
            Instruction = instruction;
            ProgressText = progressText;
            QualityText = qualityText;
            Columns = columns;
            Rows = rows;
            SubjectColor = subjectColor;
        }

        public bool Visible { get; }
        public BaseProcessingMode Mode { get; }
        public string Title { get; }
        public string Instruction { get; }
        public string ProgressText { get; }
        public string QualityText { get; }
        public int Columns { get; }
        public int Rows { get; }
        public Color SubjectColor { get; }
    }

    /// <summary>
    /// 작업 영역 한 셀의 현재 시각 상태를 View에 전달한다.
    /// </summary>
    public readonly struct ProcessingCellPresentation
    {
        /// <summary>셀의 작업 진행도와 해동 손상도를 구성한다.</summary>
        public ProcessingCellPresentation(int index, float progress, float damage)
        {
            Index = index;
            Progress = Mathf.Clamp01(progress);
            Damage = Mathf.Clamp01(damage);
        }

        public int Index { get; }
        public float Progress { get; }
        public float Damage { get; }
    }

    /// <summary>
    /// 특수 화물 기지 패널에서 표시할 문자열 종류를 정의한다.
    /// </summary>
    public enum BaseOperationsTextField
    {
        Gold,
        FrozenCargo,
        Display,
        Warehouse
    }

    /// <summary>
    /// 특수 화물 기지 패널의 버튼 의도를 정의한다.
    /// </summary>
    public enum BaseOperationsAction
    {
        FrozenPrevious,
        FrozenNext,
        ProcessSelected,
        TrophyTypePrevious,
        TrophyTypeNext,
        WarehousePrevious,
        WarehouseNext,
        SwapDisplay,
        SellWarehouse
    }

    /// <summary>
    /// 작업 오버레이에서 표시할 문자열 종류를 정의한다.
    /// </summary>
    public enum ProcessingTextField
    {
        Title,
        Instruction,
        Progress,
        Quality
    }
}
