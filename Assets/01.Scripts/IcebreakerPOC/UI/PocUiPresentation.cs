using System.Collections.Generic;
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
    /// 런 화물 목록의 한 슬롯에 표시할 자원/특수 화물 정보를 전달한다.
    /// </summary>
    public readonly struct CargoItemPresentation
    {
        /// <summary>화물 목록 한 항목의 표시 값을 불변 데이터로 구성한다.</summary>
        public CargoItemPresentation(string id, string displayName, Sprite icon, Color iconColor, int amount, float totalWeight, bool isSpecialCargo)
        {
            Id = id;
            DisplayName = displayName;
            Icon = icon;
            IconColor = iconColor;
            Amount = amount;
            TotalWeight = Mathf.Max(0f, totalWeight);
            IsSpecialCargo = isSpecialCargo;
        }

        public string Id { get; }
        public string DisplayName { get; }
        public Sprite Icon { get; }
        public Color IconColor { get; }
        public int Amount { get; }
        public float TotalWeight { get; }
        public bool IsSpecialCargo { get; }
    }

    /// <summary>
    /// 스크롤 가능한 런 화물 목록이 소비하는 표시 데이터를 전달한다.
    /// </summary>
    public readonly struct CargoInventoryPresentation
    {
        /// <summary>화물 목록 표시 여부와 정렬된 항목들을 불변 데이터로 구성한다.</summary>
        public CargoInventoryPresentation(bool visible, IReadOnlyList<CargoItemPresentation> items)
        {
            Visible = visible;
            Items = items;
        }

        public bool Visible { get; }
        public IReadOnlyList<CargoItemPresentation> Items { get; }
    }

    /// <summary>
    /// 화물 아이콘을 눌렀을 때 표시되는 버리기 메뉴 상태를 전달한다.
    /// </summary>
    public readonly struct CargoDropMenuPresentation
    {
        /// <summary>버리기 메뉴 표시 값과 가능한 수량 동작을 불변 데이터로 구성한다.</summary>
        public CargoDropMenuPresentation(bool visible, string titleText, string detailText, bool canDropOne, bool canDropTen, bool canDropAll)
        {
            Visible = visible;
            TitleText = titleText;
            DetailText = detailText;
            CanDropOne = canDropOne;
            CanDropTen = canDropTen;
            CanDropAll = canDropAll;
        }

        public bool Visible { get; }
        public string TitleText { get; }
        public string DetailText { get; }
        public bool CanDropOne { get; }
        public bool CanDropTen { get; }
        public bool CanDropAll { get; }
    }

    /// <summary>
    /// 화물 버리기 팝업에서 수행할 동작을 정의한다.
    /// </summary>
    public enum CargoDropAction
    {
        DropOne,
        DropTen,
        DropAll,
        Cancel
    }

    /// <summary>
    /// 귀환 확인 팝업의 표시 상태를 View에 전달한다.
    /// </summary>
    public readonly struct ReturnConfirmationPresentation
    {
        /// <summary>귀환 확인 팝업 표시 여부를 불변 데이터로 구성한다.</summary>
        public ReturnConfirmationPresentation(bool visible)
        {
            Visible = visible;
        }

        public bool Visible { get; }
    }

    /// <summary>
    /// 귀환 확인 팝업 버튼의 동작 종류를 정의한다.
    /// </summary>
    public enum ReturnConfirmationAction
    {
        Confirm,
        Cancel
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

    /// <summary>
    /// 기지 테스트용 디버그 자원 패널이 소비하는 표시 데이터를 전달한다.
    /// </summary>
    public readonly struct DebugResourcePresentation
    {
        /// <summary>디버그 패널 표시 여부, 보유량, 개별 지급 버튼 목록, 마지막 지급 메시지를 불변 데이터로 구성한다.</summary>
        public DebugResourcePresentation(
            bool visible,
            string inventoryText,
            IReadOnlyList<DebugGrantItemPresentation> resourceGrantItems,
            IReadOnlyList<DebugGrantItemPresentation> specialGrantItems,
            string messageText)
        {
            Visible = visible;
            InventoryText = inventoryText;
            ResourceGrantItems = resourceGrantItems;
            SpecialGrantItems = specialGrantItems;
            MessageText = messageText;
        }

        public bool Visible { get; }
        public string InventoryText { get; }
        public IReadOnlyList<DebugGrantItemPresentation> ResourceGrantItems { get; }
        public IReadOnlyList<DebugGrantItemPresentation> SpecialGrantItems { get; }
        public string MessageText { get; }
    }

    /// <summary>
    /// 디버그 패널의 개별 지급 버튼 한 칸에 표시할 런타임 카탈로그 정보를 전달한다.
    /// </summary>
    public readonly struct DebugGrantItemPresentation
    {
        /// <summary>개별 지급 버튼의 라벨과 실제 카탈로그 인덱스를 구성한다.</summary>
        public DebugGrantItemPresentation(string label, DebugResourceAction action, int index)
        {
            Label = label;
            Action = action;
            Index = index;
        }

        public string Label { get; }
        public DebugResourceAction Action { get; }
        public int Index { get; }
    }

    /// <summary>
    /// 디버그 개별 지급 슬롯이 표시할 카테고리를 정의한다.
    /// </summary>
    public enum DebugGrantCategory
    {
        Resource,
        SpecialCargo
    }

    /// <summary>
    /// 디버그 자원 패널에서 요청할 동작 종류를 정의한다.
    /// </summary>
    public enum DebugResourceAction
    {
        TogglePanel,
        ClosePanel,
        GrantResource,
        GrantAllResources,
        GrantGold,
        GrantSpecialCargo,
        ResetEngineUpgrade,
        ResetBreakerUpgrade,
        ResetCargoUpgrade,
        ResetAllUpgrades
    }

    /// <summary>
    /// 개별 자원/특수 화물 인덱스와 함께 디버그 지급 의도를 전달한다.
    /// </summary>
    public readonly struct DebugResourceActionRequest
    {
        /// <summary>디버그 동작 종류와 선택 데이터 인덱스를 불변 값으로 구성한다.</summary>
        public DebugResourceActionRequest(DebugResourceAction action, int index = -1)
        {
            Action = action;
            Index = index;
        }

        public DebugResourceAction Action { get; }
        public int Index { get; }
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
            string sessionId,
            string title,
            string instruction,
            string progressText,
            string qualityText,
            int columns,
            int rows,
            Sprite subjectSprite,
            Color subjectColor)
        {
            Visible = visible;
            Mode = mode;
            SessionId = sessionId ?? string.Empty;
            Title = title;
            Instruction = instruction;
            ProgressText = progressText;
            QualityText = qualityText;
            Columns = columns;
            Rows = rows;
            SubjectSprite = subjectSprite;
            SubjectColor = subjectColor;
        }

        public bool Visible { get; }
        public BaseProcessingMode Mode { get; }
        public string SessionId { get; }
        public string Title { get; }
        public string Instruction { get; }
        public string ProgressText { get; }
        public string QualityText { get; }
        public int Columns { get; }
        public int Rows { get; }
        public Sprite SubjectSprite { get; }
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
