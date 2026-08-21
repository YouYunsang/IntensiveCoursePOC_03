using System.Collections.Generic;
using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 런 화물 스냅샷을 아이콘/이름/개수/종류별 총 무게가 포함된 정렬된 HUD 표시 데이터로 변환한다.
    /// </summary>
    public sealed class CargoHudViewModel : MonoBehaviour
    {
        // 대량 흡수 이벤트를 UI에 반영하는 최대 갱신 주기다.
        private const float HUD_REFRESH_INTERVAL = 0.08f;

        [SerializeField, Tooltip("일반 자원의 표시 순서와 정적 화물 데이터를 제공하는 월드 설정입니다.")]
        private IceWorldGenerationConfig _worldConfig;

        [SerializeField, Tooltip("거대 자원/전리품의 표시 순서와 정적 화물 데이터를 제공하는 카탈로그입니다.")]
        private SpecialCargoCatalog _specialCargoCatalog;

        // 가장 최근 화물 수량/무게 스냅샷이다.
        private CargoSnapshot _snapshot;
        // 화물 HUD 표시 여부를 결정하는 현재 런 상태다.
        private RunState _runState = RunState.AtBase;
        // 다음 프레임 갱신이 필요한지 표시한다.
        private bool _isDirty = true;
        // 대량 이벤트를 배치 처리하기 위한 다음 UI 갱신 시각이다.
        private float _nextRefreshTime;

        /// <summary>
        /// 화물/런 상태 변경과 늦게 활성화된 View의 새로고침 요청을 구독한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.CargoChanged += HandleCargoChanged;
            GameplayEvents.RunStateChanged += HandleRunStateChanged;
            PocUiEvents.RefreshRequested += Publish;
            _isDirty = true;
        }

        /// <summary>
        /// 비활성화 시 화물 HUD 관련 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.CargoChanged -= HandleCargoChanged;
            GameplayEvents.RunStateChanged -= HandleRunStateChanged;
            PocUiEvents.RefreshRequested -= Publish;
        }

        /// <summary>
        /// 모든 슬롯 View가 활성화된 뒤 초기 화물 목록을 발행한다.
        /// </summary>
        private void Start()
        {
            Publish();
        }

        /// <summary>
        /// 대량 자원 흡수 시 수십 번 발생하는 화물 이벤트를 짧은 주기로 묶어 UI 갱신 비용을 제한한다.
        /// </summary>
        private void Update()
        {
            if (!_isDirty || Time.unscaledTime < _nextRefreshTime)
            {
                return;
            }

            _nextRefreshTime = Time.unscaledTime + HUD_REFRESH_INTERVAL;
            Publish();
        }

        /// <summary>
        /// 최신 화물 스냅샷을 캐시하고 HUD를 dirty 상태로 표시한다.
        /// </summary>
        private void HandleCargoChanged(CargoSnapshot snapshot)
        {
            _snapshot = snapshot;
            _isDirty = true;
        }

        /// <summary>
        /// 탐험 상태에서만 화물 목록이 보이도록 현재 런 상태를 캐시한다.
        /// </summary>
        private void HandleRunStateChanged(RunState state)
        {
            _runState = state;
            _isDirty = true;
            Publish();
        }

        /// <summary>
        /// 현재 카탈로그 순서를 유지한 화물 항목 목록을 만들어 View에 전달한다.
        /// </summary>
        private void Publish()
        {
            bool visible = _runState == RunState.Exploring || _runState == RunState.Returning;
            PocUiEvents.RaiseCargoInventoryChanged(new CargoInventoryPresentation(visible, BuildItems()));
            _isDirty = false;
        }

        /// <summary>
        /// 일반 자원 다음 특수 화물 순으로 정렬하고 카탈로그에 없는 ID는 마지막에 안전하게 추가한다.
        /// </summary>
        private IReadOnlyList<CargoItemPresentation> BuildItems()
        {
            List<CargoItemPresentation> items = new();
            if (_snapshot?.ItemCounts == null || _snapshot.ItemCounts.Count == 0)
            {
                return items;
            }

            HashSet<string> addedIds = new(System.StringComparer.Ordinal);
            if (_worldConfig?.Resources != null)
            {
                for (int i = 0; i < _worldConfig.Resources.Count; i++)
                {
                    ResourceDefinition resource = _worldConfig.Resources[i];
                    if (resource == null || resource.IsFuel)
                    {
                        continue;
                    }

                    TryAddDefinition(resource, items, addedIds);
                }
            }

            if (_specialCargoCatalog?.Definitions != null)
            {
                for (int i = 0; i < _specialCargoCatalog.Definitions.Count; i++)
                {
                    TryAddDefinition(_specialCargoCatalog.Definitions[i], items, addedIds);
                }
            }

            foreach (KeyValuePair<string, int> pair in _snapshot.ItemCounts)
            {
                if (pair.Value <= 0 || addedIds.Contains(pair.Key))
                {
                    continue;
                }

                items.Add(new CargoItemPresentation(
                    pair.Key,
                    "알 수 없는 화물",
                    null,
                    Color.white,
                    pair.Value,
                    0f,
                    false));
            }

            return items;
        }

        /// <summary>
        /// 현재 스냅샷에 실제 적재된 정의만 표시 목록에 추가한다.
        /// </summary>
        private void TryAddDefinition(CargoItemDefinition definition, List<CargoItemPresentation> items, HashSet<string> addedIds)
        {
            if (definition == null || !_snapshot.ItemCounts.TryGetValue(definition.Id, out int amount) || amount <= 0)
            {
                return;
            }

            items.Add(new CargoItemPresentation(
                definition.Id,
                definition.DisplayName,
                definition.Icon,
                definition.DebugColor,
                amount,
                definition.UnitWeight * amount,
                definition is SpecialCargoDefinition));
            addedIds.Add(definition.Id);
        }
    }
}
