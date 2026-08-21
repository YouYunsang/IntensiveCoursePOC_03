using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 기지 테스트용 자원 지급/업그레이드 초기화 의도를 처리하고 런타임 카탈로그 기반 디버그 패널 표시 데이터를 생성한다.
    /// </summary>
    public sealed class DebugResourceViewModel : MonoBehaviour
    {
        private const int NORMAL_RESOURCE_GRANT_AMOUNT = 10;
        private const int GOLD_GRANT_AMOUNT = 100;

        [SerializeField, Tooltip("디버그로 개별 지급할 일반 자원 목록을 제공하는 월드 설정입니다.")]
        private IceWorldGenerationConfig _worldConfig;

        [SerializeField, Tooltip("디버그로 개별 지급할 거대 자원/전리품 목록입니다.")]
        private SpecialCargoCatalog _specialCargoCatalog;

        // 디버그 패널의 자원 현황 문자열 재사용 버퍼다.
        private readonly StringBuilder _builder = new(384);
        // 현재 런 상태를 캐시해 탐험 중 기지 재화 지급을 차단한다.
        private RunState _runState = RunState.AtBase;
        // 디버그 패널의 사용자가 요청한 열림 상태다.
        private bool _isOpen;
        // 마지막 디버그 지급 결과를 패널 하단에 표시한다.
        private string _message = "버튼을 눌러 원하는 테스트 자원을 기지에 지급할 수 있습니다.";

        /// <summary>
        /// 런 상태, 세이브 변경, 디버그 UI 의도 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            ProgressionRuntime.EnsureLoaded();
            GameplayEvents.RunStateChanged += HandleRunStateChanged;
            ProgressionRuntime.Changed += HandleProgressionChanged;
            PocUiEvents.DebugResourceActionRequested += HandleActionRequested;
            PocUiEvents.RefreshRequested += Publish;
        }

        /// <summary>
        /// 비활성화 시 등록한 디버그 관련 이벤트를 해제한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.RunStateChanged -= HandleRunStateChanged;
            ProgressionRuntime.Changed -= HandleProgressionChanged;
            PocUiEvents.DebugResourceActionRequested -= HandleActionRequested;
            PocUiEvents.RefreshRequested -= Publish;
        }

        /// <summary>
        /// 모든 View 활성화 이후 초기 디버그 패널 상태를 발행한다.
        /// </summary>
        private void Start()
        {
            Publish();
        }

        /// <summary>
        /// 기지를 떠나면 디버그 패널을 닫고 최신 표시 상태를 발행한다.
        /// </summary>
        private void HandleRunStateChanged(RunState state)
        {
            _runState = state;
            if (_runState != RunState.AtBase)
            {
                _isOpen = false;
            }

            Publish();
        }

        /// <summary>
        /// 지급 또는 소비로 진행 데이터가 변경되면 디버그 보유량 표시를 갱신한다.
        /// </summary>
        private void HandleProgressionChanged()
        {
            Publish();
        }

        /// <summary>
        /// 디버그 패널 버튼/단축키 의도를 기지 상태에서만 실제 진행 데이터 변경으로 변환한다.
        /// </summary>
        private void HandleActionRequested(DebugResourceActionRequest request)
        {
            switch (request.Action)
            {
                case DebugResourceAction.TogglePanel:
                    TogglePanel();
                    return;
                case DebugResourceAction.ClosePanel:
                    _isOpen = false;
                    Publish();
                    return;
            }

            if (_runState != RunState.AtBase)
            {
                _message = "디버그 기능은 기지에서만 사용할 수 있습니다.";
                Publish();
                return;
            }

            switch (request.Action)
            {
                case DebugResourceAction.GrantResource:
                    GrantResource(request.Index);
                    break;
                case DebugResourceAction.GrantAllResources:
                    GrantAllResources();
                    break;
                case DebugResourceAction.GrantGold:
                    GrantGold();
                    break;
                case DebugResourceAction.GrantSpecialCargo:
                    GrantSpecialCargo(request.Index);
                    break;
                case DebugResourceAction.ResetEngineUpgrade:
                    ResetUpgrade(UpgradeType.Engine, "엔진");
                    break;
                case DebugResourceAction.ResetBreakerUpgrade:
                    ResetUpgrade(UpgradeType.Breaker, "쇄빙기");
                    break;
                case DebugResourceAction.ResetCargoUpgrade:
                    ResetUpgrade(UpgradeType.CargoCapacity, "자원선");
                    break;
                case DebugResourceAction.ResetAllUpgrades:
                    ResetAllUpgrades();
                    break;
            }
        }

        /// <summary>
        /// 기지 상태에서만 디버그 패널 열림 상태를 전환한다.
        /// </summary>
        private void TogglePanel()
        {
            if (_runState != RunState.AtBase)
            {
                _isOpen = false;
                Publish();
                return;
            }

            _isOpen = !_isOpen;
            Publish();
        }

        /// <summary>
        /// 선택한 일반 자원 한 종류를 테스트 수량만큼 기지 창고에 지급한다.
        /// </summary>
        private void GrantResource(int index)
        {
            ResourceDefinition resource = GetResource(index);
            if (resource == null || resource.IsFuel)
            {
                _message = "선택한 일반 자원 데이터를 확인할 수 없습니다.";
                Publish();
                return;
            }

            _message = $"{resource.DisplayName}을(를) {NORMAL_RESOURCE_GRANT_AMOUNT}개 지급했습니다.";
            ProgressionRuntime.AddResource(resource.Id, NORMAL_RESOURCE_GRANT_AMOUNT);
        }

        /// <summary>
        /// POC 일반 자원을 종류별로 테스트 수량만큼 한 번에 지급한다.
        /// </summary>
        private void GrantAllResources()
        {
            if (_worldConfig?.Resources == null)
            {
                _message = "일반 자원 목록을 확인할 수 없습니다.";
                Publish();
                return;
            }

            Dictionary<string, int> grant = new(System.StringComparer.Ordinal);
            for (int i = 0; i < _worldConfig.Resources.Count; i++)
            {
                ResourceDefinition resource = _worldConfig.Resources[i];
                if (resource != null && !resource.IsFuel)
                {
                    grant[resource.Id] = NORMAL_RESOURCE_GRANT_AMOUNT;
                }
            }

            _message = $"일반 자원을 종류별 {NORMAL_RESOURCE_GRANT_AMOUNT}개씩 지급했습니다.";
            ProgressionRuntime.AddResources(grant);
        }

        /// <summary>
        /// 골드를 POC 경제 검증용 테스트 수량만큼 지급한다.
        /// </summary>
        private void GrantGold()
        {
            _message = $"골드를 {GOLD_GRANT_AMOUNT} 지급했습니다.";
            ProgressionRuntime.AddGold(GOLD_GRANT_AMOUNT);
        }

        /// <summary>
        /// 선택한 거대 자원 또는 전리품을 얼어붙은 상태로 기지 처리 대기열에 한 개 지급한다.
        /// </summary>
        private void GrantSpecialCargo(int index)
        {
            SpecialCargoDefinition definition = GetSpecialCargo(index);
            if (definition == null)
            {
                _message = "선택한 특수 화물 데이터를 확인할 수 없습니다.";
                Publish();
                return;
            }

            _message = $"{definition.DisplayName}을(를) 해동 대기 화물로 1개 지급했습니다.";
            ProgressionRuntime.AddFrozenSpecialCargo(definition.Id, definition.Kind, 1);
        }

        /// <summary>
        /// 선택한 업그레이드만 0레벨로 초기화한다. 소비했던 자원은 환불하지 않는다.
        /// </summary>
        private void ResetUpgrade(UpgradeType type, string displayName)
        {
            ProgressionRuntime.ResetUpgrade(type);
            _message = $"{displayName} 업그레이드를 0레벨로 초기화했습니다. 사용한 자원은 환불하지 않습니다.";
        }

        /// <summary>
        /// 엔진/쇄빙기/자원선 업그레이드를 모두 0레벨로 초기화한다. 소비했던 자원은 환불하지 않는다.
        /// </summary>
        private void ResetAllUpgrades()
        {
            ProgressionRuntime.ResetAllUpgrades();
            _message = "모든 업그레이드를 0레벨로 초기화했습니다. 사용한 자원은 환불하지 않습니다.";
        }

        /// <summary>
        /// 월드 설정에서 지정 인덱스의 일반 자원을 안전하게 반환한다.
        /// </summary>
        private ResourceDefinition GetResource(int index)
        {
            if (_worldConfig?.Resources == null || index < 0 || index >= _worldConfig.Resources.Count)
            {
                return null;
            }

            return _worldConfig.Resources[index];
        }

        /// <summary>
        /// 특수 화물 카탈로그에서 지정 인덱스 정의를 안전하게 반환한다.
        /// </summary>
        private SpecialCargoDefinition GetSpecialCargo(int index)
        {
            if (_specialCargoCatalog?.Definitions == null || index < 0 || index >= _specialCargoCatalog.Definitions.Count)
            {
                return null;
            }

            return _specialCargoCatalog.Definitions[index];
        }

        /// <summary>
        /// 현재 보유량과 런타임 카탈로그 기반 개별 지급 목록을 Debug View에 발행한다.
        /// </summary>
        private void Publish()
        {
            bool visible = _runState == RunState.AtBase && _isOpen;
            PocUiEvents.RaiseDebugResourceChanged(new DebugResourcePresentation(
                visible,
                BuildInventoryText(),
                BuildResourceGrantItems(),
                BuildSpecialGrantItems(),
                _message));
        }

        /// <summary>
        /// Scene 생성 시 데이터 참조 유무와 무관하게 런타임 일반 자원 목록에서 개별 지급 버튼 데이터를 만든다.
        /// </summary>
        private IReadOnlyList<DebugGrantItemPresentation> BuildResourceGrantItems()
        {
            if (_worldConfig?.Resources == null)
            {
                return System.Array.Empty<DebugGrantItemPresentation>();
            }

            List<DebugGrantItemPresentation> items = new(_worldConfig.Resources.Count);
            for (int i = 0; i < _worldConfig.Resources.Count; i++)
            {
                ResourceDefinition resource = _worldConfig.Resources[i];
                if (resource == null || resource.IsFuel)
                {
                    continue;
                }

                items.Add(new DebugGrantItemPresentation(
                    $"{resource.DisplayName} +{NORMAL_RESOURCE_GRANT_AMOUNT}",
                    DebugResourceAction.GrantResource,
                    i));
            }

            return items;
        }

        /// <summary>
        /// 런타임 특수 화물 카탈로그에서 거대 자원/전리품 개별 지급 버튼 데이터를 만든다.
        /// </summary>
        private IReadOnlyList<DebugGrantItemPresentation> BuildSpecialGrantItems()
        {
            if (_specialCargoCatalog?.Definitions == null)
            {
                return System.Array.Empty<DebugGrantItemPresentation>();
            }

            List<DebugGrantItemPresentation> items = new(_specialCargoCatalog.Definitions.Count);
            for (int i = 0; i < _specialCargoCatalog.Definitions.Count; i++)
            {
                SpecialCargoDefinition definition = _specialCargoCatalog.Definitions[i];
                if (definition == null)
                {
                    continue;
                }

                items.Add(new DebugGrantItemPresentation(
                    $"{definition.DisplayName} +1",
                    DebugResourceAction.GrantSpecialCargo,
                    i));
            }

            return items;
        }

        /// <summary>
        /// 일반 자원, 골드, 특수 화물 대기열 수량을 한눈에 확인할 수 있는 문자열을 만든다.
        /// </summary>
        private string BuildInventoryText()
        {
            _builder.Clear();
            _builder.Append("골드  ").Append(ProgressionRuntime.GetGold()).Append('\n');

            if (_worldConfig?.Resources != null)
            {
                int visibleIndex = 0;
                for (int i = 0; i < _worldConfig.Resources.Count; i++)
                {
                    ResourceDefinition resource = _worldConfig.Resources[i];
                    if (resource == null || resource.IsFuel)
                    {
                        continue;
                    }

                    _builder.Append(resource.DisplayName)
                        .Append("  ")
                        .Append(ProgressionRuntime.GetResourceAmount(resource.Id));

                    visibleIndex++;
                    if (visibleIndex % 3 == 0)
                    {
                        _builder.Append('\n');
                    }
                    else
                    {
                        _builder.Append("     ");
                    }
                }
            }

            IReadOnlyList<SpecialCargoRecord> specialCargo = ProgressionRuntime.GetSpecialCargoSnapshot();
            int frozenCount = 0;
            for (int i = 0; i < specialCargo.Count; i++)
            {
                if (specialCargo[i].State == SpecialCargoStorageState.Frozen)
                {
                    frozenCount++;
                }
            }

            _builder.Append("\n해동 대기 특수 화물  ").Append(frozenCount);
            return _builder.ToString();
        }
    }
}
