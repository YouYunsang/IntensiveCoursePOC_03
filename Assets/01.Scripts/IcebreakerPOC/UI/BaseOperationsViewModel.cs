using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 얼어붙은 특수 화물, 전리품 전시대, 창고 판매 데이터를 기지 UI 전용 프레젠테이션으로 변환한다.
    /// </summary>
    public sealed class BaseOperationsViewModel : MonoBehaviour
    {
        [SerializeField, Tooltip("특수 화물 ID를 표시/수익 데이터로 변환하는 카탈로그입니다.")]
        private SpecialCargoCatalog _catalog;

        // 표시 문자열 재사용을 위한 버퍼다.
        private readonly StringBuilder _builder = new(384);
        // 현재 기지 상태 여부를 UI 요청 차단에 사용한다.
        private RunState _runState = RunState.AtBase;
        // 얼어붙은 처리 대기 화물 선택 인덱스다.
        private int _selectedFrozenIndex;
        // 전리품 종류 선택 인덱스다.
        private int _selectedTrophyDefinitionIndex;
        // 선택한 전리품 종류의 창고 복제본 인덱스다.
        private int _selectedWarehouseIndex;

        /// <summary>
        /// 진행 데이터/런 상태/기지 UI 의도 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            ProgressionRuntime.EnsureLoaded();
            ProgressionRuntime.Changed += Publish;
            GameplayEvents.RunStateChanged += HandleRunStateChanged;
            PocUiEvents.BaseOperationsActionRequested += HandleActionRequested;
            PocUiEvents.RefreshRequested += Publish;
        }

        /// <summary>
        /// 비활성화 시 등록한 모든 이벤트를 해제한다.
        /// </summary>
        private void OnDisable()
        {
            ProgressionRuntime.Changed -= Publish;
            GameplayEvents.RunStateChanged -= HandleRunStateChanged;
            PocUiEvents.BaseOperationsActionRequested -= HandleActionRequested;
            PocUiEvents.RefreshRequested -= Publish;
        }

        /// <summary>
        /// 모든 View가 활성화된 뒤 초기 특수 화물 프레젠테이션을 발행한다.
        /// </summary>
        private void Start()
        {
            Publish();
        }

        /// <summary>
        /// 기지/탐험 상태를 저장하고 기지 패널 가시성을 즉시 반영한다.
        /// </summary>
        private void HandleRunStateChanged(RunState state)
        {
            _runState = state;
            Publish();
        }

        /// <summary>
        /// 기지 패널 버튼 의도를 선택 이동, 해동 시작, 전시 교체, 판매 동작으로 변환한다.
        /// </summary>
        private void HandleActionRequested(BaseOperationsAction action)
        {
            if (_runState != RunState.AtBase)
            {
                return;
            }

            IReadOnlyList<SpecialCargoRecord> records = ProgressionRuntime.GetSpecialCargoSnapshot();
            List<SpecialCargoRecord> frozen = BuildFrozenList(records);
            List<TrophyDefinition> trophyDefinitions = BuildTrophyDefinitions();

            switch (action)
            {
                case BaseOperationsAction.FrozenPrevious:
                    CycleIndex(ref _selectedFrozenIndex, frozen.Count, -1);
                    break;
                case BaseOperationsAction.FrozenNext:
                    CycleIndex(ref _selectedFrozenIndex, frozen.Count, 1);
                    break;
                case BaseOperationsAction.ProcessSelected:
                    if (frozen.Count > 0)
                    {
                        _selectedFrozenIndex = Mathf.Clamp(_selectedFrozenIndex, 0, frozen.Count - 1);
                        PocUiEvents.RequestBeginProcessing(frozen[_selectedFrozenIndex].InstanceId);
                    }
                    break;
                case BaseOperationsAction.TrophyTypePrevious:
                    CycleIndex(ref _selectedTrophyDefinitionIndex, trophyDefinitions.Count, -1);
                    _selectedWarehouseIndex = 0;
                    break;
                case BaseOperationsAction.TrophyTypeNext:
                    CycleIndex(ref _selectedTrophyDefinitionIndex, trophyDefinitions.Count, 1);
                    _selectedWarehouseIndex = 0;
                    break;
                case BaseOperationsAction.WarehousePrevious:
                    CycleWarehouse(records, trophyDefinitions, -1);
                    break;
                case BaseOperationsAction.WarehouseNext:
                    CycleWarehouse(records, trophyDefinitions, 1);
                    break;
                case BaseOperationsAction.SwapDisplay:
                    TrySwapSelectedWarehouse(records, trophyDefinitions);
                    break;
                case BaseOperationsAction.SellWarehouse:
                    TrySellSelectedWarehouse(records, trophyDefinitions);
                    break;
            }

            Publish();
        }

        /// <summary>
        /// 현재 영구 상태를 읽어 골드/처리 대기/전시/창고 정보를 한 번에 UI에 발행한다.
        /// </summary>
        private void Publish()
        {
            IReadOnlyList<SpecialCargoRecord> records = ProgressionRuntime.GetSpecialCargoSnapshot();
            List<SpecialCargoRecord> frozen = BuildFrozenList(records);
            List<TrophyDefinition> trophyDefinitions = BuildTrophyDefinitions();

            ClampSelections(frozen.Count, trophyDefinitions.Count);
            TrophyDefinition selectedTrophy = trophyDefinitions.Count > 0 ? trophyDefinitions[_selectedTrophyDefinitionIndex] : null;
            List<SpecialCargoRecord> warehouse = selectedTrophy != null ? BuildWarehouseList(records, selectedTrophy.Id) : new List<SpecialCargoRecord>();
            if (warehouse.Count == 0)
            {
                _selectedWarehouseIndex = 0;
            }
            else
            {
                _selectedWarehouseIndex = Mathf.Clamp(_selectedWarehouseIndex, 0, warehouse.Count - 1);
            }

            bool visible = _runState == RunState.AtBase;
            PocUiEvents.RaiseBaseOperationsChanged(new BaseOperationsPresentation(
                visible,
                $"GOLD  {ProgressionRuntime.GetGold()}",
                BuildFrozenText(frozen),
                BuildDisplayText(records, selectedTrophy),
                BuildWarehouseText(warehouse, selectedTrophy),
                frozen.Count > 1,
                frozen.Count > 0,
                trophyDefinitions.Count > 1,
                warehouse.Count > 1,
                warehouse.Count > 0,
                warehouse.Count > 0));
        }

        /// <summary>
        /// 모든 Frozen 상태의 거대 자원/전리품을 순서가 안정적인 리스트로 수집한다.
        /// </summary>
        private static List<SpecialCargoRecord> BuildFrozenList(IReadOnlyList<SpecialCargoRecord> records)
        {
            List<SpecialCargoRecord> result = new();
            if (records == null)
            {
                return result;
            }

            for (int i = 0; i < records.Count; i++)
            {
                SpecialCargoRecord record = records[i];
                if (record.State == SpecialCargoStorageState.Frozen)
                {
                    result.Add(record);
                }
            }

            return result;
        }

        /// <summary>
        /// 카탈로그에서 전리품 정의만 원래 데이터 순서대로 수집한다.
        /// </summary>
        private List<TrophyDefinition> BuildTrophyDefinitions()
        {
            List<TrophyDefinition> result = new();
            if (_catalog?.Definitions == null)
            {
                return result;
            }

            for (int i = 0; i < _catalog.Definitions.Count; i++)
            {
                if (_catalog.Definitions[i] is TrophyDefinition trophy)
                {
                    result.Add(trophy);
                }
            }

            return result;
        }

        /// <summary>
        /// 선택한 전리품 종류와 일치하는 창고 복제본만 수집한다.
        /// </summary>
        private static List<SpecialCargoRecord> BuildWarehouseList(IReadOnlyList<SpecialCargoRecord> records, string definitionId)
        {
            List<SpecialCargoRecord> result = new();
            for (int i = 0; i < records.Count; i++)
            {
                SpecialCargoRecord record = records[i];
                if (record.Kind == SpecialCargoKind.Trophy && record.State == SpecialCargoStorageState.Warehouse &&
                    string.Equals(record.DefinitionId, definitionId, System.StringComparison.Ordinal))
                {
                    result.Add(record);
                }
            }

            return result;
        }

        /// <summary>
        /// 선택된 Frozen 화물의 이름/종류/무게와 처리 대기 개수를 구성한다.
        /// </summary>
        private string BuildFrozenText(IReadOnlyList<SpecialCargoRecord> frozen)
        {
            if (frozen == null || frozen.Count == 0)
            {
                return "FROZEN CARGO\nNo special cargo waiting for thaw.";
            }

            _selectedFrozenIndex = Mathf.Clamp(_selectedFrozenIndex, 0, frozen.Count - 1);
            SpecialCargoRecord record = frozen[_selectedFrozenIndex];
            SpecialCargoDefinition definition = _catalog != null ? _catalog.FindById(record.DefinitionId) : null;
            string name = definition != null ? definition.DisplayName : record.DefinitionId;
            string kind = record.Kind == SpecialCargoKind.Trophy ? "TROPHY" : "GIANT RESOURCE";
            float weight = definition != null ? definition.UnitWeight : 0f;
            return $"FROZEN CARGO  {_selectedFrozenIndex + 1}/{frozen.Count}\n{name}  |  {kind}  |  {weight:0.0}kg\nThaw before permanent acquisition.";
        }

        /// <summary>
        /// 선택한 전리품 종류의 현재 전시품 품질과 한 런 골드 생산량을 구성한다.
        /// </summary>
        private static string BuildDisplayText(IReadOnlyList<SpecialCargoRecord> records, TrophyDefinition selectedTrophy)
        {
            if (selectedTrophy == null)
            {
                return "TROPHY DISPLAY\nNo trophy definitions available.";
            }

            SpecialCargoRecord displayed = null;
            for (int i = 0; i < records.Count; i++)
            {
                SpecialCargoRecord record = records[i];
                if (record.Kind == SpecialCargoKind.Trophy && record.State == SpecialCargoStorageState.Displayed &&
                    string.Equals(record.DefinitionId, selectedTrophy.Id, System.StringComparison.Ordinal))
                {
                    displayed = record;
                    break;
                }
            }

            if (displayed == null)
            {
                return $"TROPHY DISPLAY\n{selectedTrophy.DisplayName}\nNot discovered yet.";
            }

            int income = Mathf.Max(0, Mathf.RoundToInt(selectedTrophy.GoldPerRun * displayed.Quality));
            return $"TROPHY DISPLAY\n{selectedTrophy.DisplayName}\nQuality {displayed.Quality * 100f:0}%  |  +{income} Gold / run";
        }

        /// <summary>
        /// 선택한 전리품 종류의 창고 복제본 품질과 예상 판매가를 구성한다.
        /// </summary>
        private string BuildWarehouseText(IReadOnlyList<SpecialCargoRecord> warehouse, TrophyDefinition selectedTrophy)
        {
            if (selectedTrophy == null)
            {
                return "WAREHOUSE\nNo trophy selected.";
            }

            if (warehouse == null || warehouse.Count == 0)
            {
                return $"WAREHOUSE\n{selectedTrophy.DisplayName}\nNo duplicate copies.";
            }

            _selectedWarehouseIndex = Mathf.Clamp(_selectedWarehouseIndex, 0, warehouse.Count - 1);
            SpecialCargoRecord record = warehouse[_selectedWarehouseIndex];
            int saleValue = Mathf.Max(0, Mathf.RoundToInt(selectedTrophy.BaseSaleValue * record.Quality));
            return $"WAREHOUSE COPY  {_selectedWarehouseIndex + 1}/{warehouse.Count}\n{selectedTrophy.DisplayName}\nQuality {record.Quality * 100f:0}%  |  Sale {saleValue} Gold";
        }

        /// <summary>
        /// 선택한 전리품 종류의 창고 인덱스를 이전/다음 복제본으로 순환시킨다.
        /// </summary>
        private void CycleWarehouse(IReadOnlyList<SpecialCargoRecord> records, IReadOnlyList<TrophyDefinition> trophyDefinitions, int direction)
        {
            if (trophyDefinitions.Count == 0)
            {
                _selectedWarehouseIndex = 0;
                return;
            }

            _selectedTrophyDefinitionIndex = Mathf.Clamp(_selectedTrophyDefinitionIndex, 0, trophyDefinitions.Count - 1);
            List<SpecialCargoRecord> warehouse = BuildWarehouseList(records, trophyDefinitions[_selectedTrophyDefinitionIndex].Id);
            CycleIndex(ref _selectedWarehouseIndex, warehouse.Count, direction);
        }

        /// <summary>
        /// 선택한 창고 복제본과 동일 종류의 현재 전시품을 교체한다.
        /// </summary>
        private void TrySwapSelectedWarehouse(IReadOnlyList<SpecialCargoRecord> records, IReadOnlyList<TrophyDefinition> trophyDefinitions)
        {
            if (!TryGetSelectedWarehouse(records, trophyDefinitions, out SpecialCargoRecord record, out TrophyDefinition trophy))
            {
                return;
            }

            if (ProgressionRuntime.TrySwapTrophyWithDisplay(record.InstanceId))
            {
                GameplayEvents.RaisePocMessage($"{trophy.DisplayName} 전시품을 창고 복제본과 교체했습니다.");
                _selectedWarehouseIndex = 0;
            }
        }

        /// <summary>
        /// 선택한 창고 복제본을 품질 보정 가격으로 판매한다.
        /// </summary>
        private void TrySellSelectedWarehouse(IReadOnlyList<SpecialCargoRecord> records, IReadOnlyList<TrophyDefinition> trophyDefinitions)
        {
            if (!TryGetSelectedWarehouse(records, trophyDefinitions, out SpecialCargoRecord record, out TrophyDefinition trophy))
            {
                return;
            }

            int saleValue = Mathf.Max(0, Mathf.RoundToInt(trophy.BaseSaleValue * record.Quality));
            if (ProgressionRuntime.TrySellWarehouseTrophy(record.InstanceId, saleValue))
            {
                GameplayEvents.RaisePocMessage($"{trophy.DisplayName} 복제본을 {saleValue} Gold에 판매했습니다.");
                _selectedWarehouseIndex = 0;
            }
        }

        /// <summary>
        /// 현재 선택 상태에서 실제 창고 복제본과 해당 전리품 정의를 안전하게 반환한다.
        /// </summary>
        private bool TryGetSelectedWarehouse(
            IReadOnlyList<SpecialCargoRecord> records,
            IReadOnlyList<TrophyDefinition> trophyDefinitions,
            out SpecialCargoRecord record,
            out TrophyDefinition trophy)
        {
            record = null;
            trophy = null;
            if (trophyDefinitions.Count == 0)
            {
                return false;
            }

            _selectedTrophyDefinitionIndex = Mathf.Clamp(_selectedTrophyDefinitionIndex, 0, trophyDefinitions.Count - 1);
            trophy = trophyDefinitions[_selectedTrophyDefinitionIndex];
            List<SpecialCargoRecord> warehouse = BuildWarehouseList(records, trophy.Id);
            if (warehouse.Count == 0)
            {
                return false;
            }

            _selectedWarehouseIndex = Mathf.Clamp(_selectedWarehouseIndex, 0, warehouse.Count - 1);
            record = warehouse[_selectedWarehouseIndex];
            return true;
        }

        /// <summary>
        /// 데이터 수가 바뀐 경우 현재 선택 인덱스를 안전 범위로 보정한다.
        /// </summary>
        private void ClampSelections(int frozenCount, int trophyDefinitionCount)
        {
            _selectedFrozenIndex = frozenCount > 0 ? Mathf.Clamp(_selectedFrozenIndex, 0, frozenCount - 1) : 0;
            _selectedTrophyDefinitionIndex = trophyDefinitionCount > 0 ? Mathf.Clamp(_selectedTrophyDefinitionIndex, 0, trophyDefinitionCount - 1) : 0;
        }

        /// <summary>
        /// 선택 인덱스를 데이터 개수 안에서 양방향 순환시킨다.
        /// </summary>
        private static void CycleIndex(ref int index, int count, int direction)
        {
            if (count <= 0)
            {
                index = 0;
                return;
            }

            index = (index + direction + count) % count;
        }
    }
}
