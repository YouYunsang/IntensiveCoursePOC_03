using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 기지 자원과 업그레이드 데이터를 UI 전용 프레젠테이션으로 변환하고 버튼 의도를 게임 이벤트로 전달한다.
    /// </summary>
    public sealed class BaseMenuViewModel : MonoBehaviour
    {
        [SerializeField, Tooltip("업그레이드 단계별 비용 데이터입니다.")]
        private UpgradeCatalog _upgradeCatalog;

        [SerializeField, Tooltip("기지에 보유한 POC 6종 자원의 표시 순서를 제공하는 데이터입니다.")]
        private IceWorldGenerationConfig _worldConfig;

        [SerializeField, Tooltip("엔진 업그레이드 효과 표시용 연료 설정입니다.")]
        private FuelConfig _fuelConfig;

        [SerializeField, Tooltip("쇄빙기 업그레이드 효과 표시용 설정입니다.")]
        private BreakerConfig _breakerConfig;

        [SerializeField, Tooltip("화물선 적재량 업그레이드 효과 표시용 설정입니다.")]
        private CargoConfig _cargoConfig;

        // 프레젠테이션 문자열 재사용을 위한 버퍼다.
        private readonly StringBuilder _builder = new(256);
        // 현재 기지/탐험 상태를 캐시해 잘못된 UI 요청을 차단한다.
        private RunState _runState = RunState.AtBase;
        // 마지막 시스템 안내 문구를 기지 화면에도 표시한다.
        private string _message = "출항 버튼을 눌러 탐사를 시작하세요.";

        /// <summary>
        /// 게임 상태, 진행 데이터, UI 의도 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            ProgressionRuntime.EnsureLoaded();
            GameplayEvents.RunStateChanged += HandleRunStateChanged;
            GameplayEvents.UpgradeChanged += HandleUpgradeChanged;
            GameplayEvents.PocMessageRaised += HandlePocMessage;
            ProgressionRuntime.Changed += HandleProgressionChanged;
            PocUiEvents.DepartRequested += HandleDepartRequested;
            PocUiEvents.UpgradeRequested += HandleUiUpgradeRequested;
            PocUiEvents.RefreshRequested += Publish;
        }

        /// <summary>
        /// 비활성화 시 등록한 모든 이벤트를 해제한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.RunStateChanged -= HandleRunStateChanged;
            GameplayEvents.UpgradeChanged -= HandleUpgradeChanged;
            GameplayEvents.PocMessageRaised -= HandlePocMessage;
            ProgressionRuntime.Changed -= HandleProgressionChanged;
            PocUiEvents.DepartRequested -= HandleDepartRequested;
            PocUiEvents.UpgradeRequested -= HandleUiUpgradeRequested;
            PocUiEvents.RefreshRequested -= Publish;
        }

        /// <summary>
        /// 모든 View가 OnEnable을 마친 다음 초기 기지 프레젠테이션을 발행한다.
        /// </summary>
        private void Start()
        {
            Publish();
        }

        /// <summary>
        /// 런 상태를 갱신하고 기지 화면 표시 여부를 즉시 반영한다.
        /// </summary>
        private void HandleRunStateChanged(RunState state)
        {
            _runState = state;
            Publish();
        }

        /// <summary>
        /// 업그레이드 완료 직후 레벨/비용/버튼 상태를 다시 계산한다.
        /// </summary>
        private void HandleUpgradeChanged(UpgradeType type, int level)
        {
            Publish();
        }

        /// <summary>
        /// 세이브 자원 수량이 바뀌면 모든 비용 표시를 갱신한다.
        /// </summary>
        private void HandleProgressionChanged()
        {
            Publish();
        }

        /// <summary>
        /// 시스템 메시지를 저장해 현재 기지 화면에 표시한다.
        /// </summary>
        private void HandlePocMessage(string message)
        {
            _message = message ?? string.Empty;
            PublishBaseMenu();
        }

        /// <summary>
        /// 출항 버튼 요청을 기지 상태에서만 게임 런 시작 이벤트로 전달한다.
        /// </summary>
        private void HandleDepartRequested()
        {
            if (_runState != RunState.AtBase)
            {
                return;
            }

            GameplayEvents.RequestRunStart();
        }

        /// <summary>
        /// 업그레이드 버튼 요청을 구매 가능한 기지 상태에서만 UpgradeService로 전달한다.
        /// </summary>
        private void HandleUiUpgradeRequested(UpgradeType type)
        {
            if (_runState != RunState.AtBase)
            {
                return;
            }

            UpgradeCardPresentation card = BuildUpgradeCard(type);
            if (!card.CanPurchase)
            {
                return;
            }

            GameplayEvents.RaiseUpgradeRequested(type);
        }

        /// <summary>
        /// 기지 화면과 세 종류 업그레이드 카드의 최신 표시 데이터를 모두 발행한다.
        /// </summary>
        private void Publish()
        {
            PublishBaseMenu();
            PocUiEvents.RaiseUpgradeCardChanged(BuildUpgradeCard(UpgradeType.Engine));
            PocUiEvents.RaiseUpgradeCardChanged(BuildUpgradeCard(UpgradeType.Breaker));
            PocUiEvents.RaiseUpgradeCardChanged(BuildUpgradeCard(UpgradeType.CargoCapacity));
        }

        /// <summary>
        /// 기지 메뉴 표시 여부와 보유 자원 문자열을 발행한다.
        /// </summary>
        private void PublishBaseMenu()
        {
            bool visible = _runState == RunState.AtBase;
            PocUiEvents.RaiseBaseMenuChanged(new BaseMenuPresentation(visible, visible, BuildBaseResourcesText(), _message));
        }

        /// <summary>
        /// 현재 레벨, 다음 효과, 비용, 구매 가능 여부를 업그레이드 카드 프레젠테이션으로 만든다.
        /// </summary>
        private UpgradeCardPresentation BuildUpgradeCard(UpgradeType type)
        {
            int currentLevel = ProgressionRuntime.GetUpgradeLevel(type);
            int maxLevel = _upgradeCatalog != null ? _upgradeCatalog.GetMaxLevel(type) : currentLevel;
            bool isMaxLevel = _upgradeCatalog == null || currentLevel >= maxLevel;
            UpgradeCatalog.UpgradeLevelCost nextCost = isMaxLevel || _upgradeCatalog == null
                ? null
                : _upgradeCatalog.GetNextCost(type, currentLevel);
            bool canPurchase = _runState == RunState.AtBase && nextCost != null && ProgressionRuntime.CanAfford(nextCost.Costs);

            string levelText = isMaxLevel
                ? $"Lv.{currentLevel} / MAX"
                : $"Lv.{currentLevel}  →  Lv.{currentLevel + 1}";
            string buttonText = isMaxLevel ? "MAX" : canPurchase ? "UPGRADE" : "RESOURCE SHORT";

            return new UpgradeCardPresentation(
                type,
                GetUpgradeTitle(type),
                levelText,
                BuildEffectText(type, currentLevel, isMaxLevel),
                BuildCostText(nextCost, isMaxLevel),
                buttonText,
                canPurchase,
                isMaxLevel);
        }

        /// <summary>
        /// 업그레이드 종류에 맞는 사용자 표시 이름을 반환한다.
        /// </summary>
        private static string GetUpgradeTitle(UpgradeType type)
        {
            return type switch
            {
                UpgradeType.Engine => "ENGINE",
                UpgradeType.Breaker => "ICE BREAKER",
                UpgradeType.CargoCapacity => "CARGO SHIP",
                _ => type.ToString().ToUpperInvariant()
            };
        }

        /// <summary>
        /// 현재 단계와 다음 단계의 실제 설정 값을 비교한 효과 문구를 만든다.
        /// </summary>
        private string BuildEffectText(UpgradeType type, int currentLevel, bool isMaxLevel)
        {
            int nextLevel = currentLevel + 1;
            switch (type)
            {
                case UpgradeType.Engine:
                {
                    float current = _fuelConfig != null ? _fuelConfig.GetConsumptionMultiplier(currentLevel) : 1f;
                    if (isMaxLevel || _fuelConfig == null)
                    {
                        return $"Fuel consumption: {current * 100f:0}%";
                    }

                    float next = _fuelConfig.GetConsumptionMultiplier(nextLevel);
                    return $"Fuel consumption: {current * 100f:0}%  →  {next * 100f:0}%";
                }
                case UpgradeType.Breaker:
                {
                    BreakerConfig.LevelStats current = _breakerConfig?.GetLevelStats(currentLevel);
                    BreakerConfig.LevelStats next = _breakerConfig?.GetLevelStats(nextLevel);
                    if (current == null)
                    {
                        return "Breaker performance data unavailable";
                    }

                    if (isMaxLevel || next == null)
                    {
                        return $"Tier {current.BreakerTier} / {current.DamagePerSecond:0} DPS";
                    }

                    return $"Tier {current.BreakerTier} / {current.DamagePerSecond:0} DPS  →  Tier {next.BreakerTier} / {next.DamagePerSecond:0} DPS";
                }
                case UpgradeType.CargoCapacity:
                {
                    float current = _cargoConfig != null ? _cargoConfig.GetMaxWeight(currentLevel) : 0f;
                    if (isMaxLevel || _cargoConfig == null)
                    {
                        return $"Capacity: {current:0} kg";
                    }

                    float next = _cargoConfig.GetMaxWeight(nextLevel);
                    return $"Capacity: {current:0} kg  →  {next:0} kg";
                }
                default:
                    return string.Empty;
            }
        }

        /// <summary>
        /// 다음 레벨 비용을 현재 보유량/필요량 형태로 구성한다.
        /// </summary>
        private string BuildCostText(UpgradeCatalog.UpgradeLevelCost nextCost, bool isMaxLevel)
        {
            if (isMaxLevel)
            {
                return "Upgrade complete";
            }

            if (nextCost?.Costs == null || nextCost.Costs.Count == 0)
            {
                return "Upgrade cost unavailable";
            }

            _builder.Clear();
            _builder.Append("Cost  ");
            for (int i = 0; i < nextCost.Costs.Count; i++)
            {
                UpgradeCatalog.ResourceCost cost = nextCost.Costs[i];
                if (cost?.Resource == null)
                {
                    continue;
                }

                if (_builder.Length > 6)
                {
                    _builder.Append("   ");
                }

                int current = ProgressionRuntime.GetResourceAmount(cost.Resource.Id);
                _builder.Append(cost.Resource.DisplayName).Append(' ').Append(current).Append('/').Append(cost.Amount);
            }

            return _builder.ToString();
        }

        /// <summary>
        /// POC 6종 기지 자원의 현재 보유량을 읽기 쉬운 두 줄 문자열로 구성한다.
        /// </summary>
        private string BuildBaseResourcesText()
        {
            if (_worldConfig?.Resources == null || _worldConfig.Resources.Count == 0)
            {
                return "Base resources unavailable";
            }

            _builder.Clear();
            _builder.Append("Gold  ").Append(ProgressionRuntime.GetGold()).Append('\n');
            for (int i = 0; i < _worldConfig.Resources.Count; i++)
            {
                ResourceDefinition resource = _worldConfig.Resources[i];
                if (resource == null || resource.IsFuel)
                {
                    continue;
                }

                if (i > 0)
                {
                    _builder.Append(i == 3 ? '\n' : "     ");
                }

                _builder.Append(resource.DisplayName)
                    .Append("  ")
                    .Append(ProgressionRuntime.GetResourceAmount(resource.Id));
            }

            return _builder.ToString();
        }
    }
}
