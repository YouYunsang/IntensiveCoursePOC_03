using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 런과 기지 사이에 유지되는 업그레이드, 일반 자원, 골드, 특수 화물 영구 진행 데이터를 관리한다.
    /// </summary>
    public static class ProgressionRuntime
    {
        [Serializable]
        private sealed class ResourceSaveEntry
        {
            [SerializeField] private string _id;
            [SerializeField] private int _amount;

            public string Id { get => _id; set => _id = value; }
            public int Amount { get => _amount; set => _amount = value; }
        }

        [Serializable]
        private sealed class SpecialCargoSaveEntry
        {
            [SerializeField] private string _instanceId;
            [SerializeField] private string _definitionId;
            [SerializeField] private int _kind;
            [SerializeField] private int _state;
            [SerializeField] private float _quality = 1f;

            public string InstanceId { get => _instanceId; set => _instanceId = value; }
            public string DefinitionId { get => _definitionId; set => _definitionId = value; }
            public SpecialCargoKind Kind { get => (SpecialCargoKind)_kind; set => _kind = (int)value; }
            public SpecialCargoStorageState State { get => (SpecialCargoStorageState)_state; set => _state = (int)value; }
            public float Quality { get => _quality; set => _quality = Mathf.Clamp01(value); }
        }

        [Serializable]
        private sealed class SaveData
        {
            [SerializeField] private int _engineLevel;
            [SerializeField] private int _breakerLevel;
            [SerializeField] private int _cargoLevel;
            [SerializeField] private int _gold;
            [SerializeField] private List<ResourceSaveEntry> _resources = new();
            [SerializeField] private List<SpecialCargoSaveEntry> _specialCargo = new();

            public int EngineLevel { get => _engineLevel; set => _engineLevel = value; }
            public int BreakerLevel { get => _breakerLevel; set => _breakerLevel = value; }
            public int CargoLevel { get => _cargoLevel; set => _cargoLevel = value; }
            public int Gold { get => _gold; set => _gold = value; }
            public List<ResourceSaveEntry> Resources { get => _resources; set => _resources = value; }
            public List<SpecialCargoSaveEntry> SpecialCargo { get => _specialCargo; set => _specialCargo = value; }
        }

        private const string SAVE_FILE_NAME = "icebreaker_poc_save.json";
        private static SaveData _data;
        private static Dictionary<string, int> _resourceLookup;

        public static event Action Changed;

        /// <summary>
        /// Domain Reload 설정과 무관하게 플레이 시작 시 런타임 캐시를 초기화한다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntime()
        {
            _data = null;
            _resourceLookup = null;
            Changed = null;
        }

        /// <summary>
        /// 세이브가 아직 로드되지 않았다면 파일에서 읽고 누락된 신규 필드를 보정한 뒤 조회 캐시를 구성한다.
        /// </summary>
        public static void EnsureLoaded()
        {
            if (_data != null)
            {
                return;
            }

            string path = GetSavePath();
            if (File.Exists(path))
            {
                try
                {
                    _data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                }
                catch (Exception exception)
                {
                    Debug.LogWarning($"[Icebreaker POC] Save load failed. A new save will be used. {exception.Message}");
                }
            }

            _data ??= new SaveData();
            _data.Resources ??= new List<ResourceSaveEntry>();
            _data.SpecialCargo ??= new List<SpecialCargoSaveEntry>();
            RebuildResourceLookup();
            SanitizeSpecialCargo();
        }

        /// <summary>
        /// 현재 업그레이드 레벨을 반환한다.
        /// </summary>
        public static int GetUpgradeLevel(UpgradeType type)
        {
            EnsureLoaded();
            return type switch
            {
                UpgradeType.Engine => _data.EngineLevel,
                UpgradeType.Breaker => _data.BreakerLevel,
                UpgradeType.CargoCapacity => _data.CargoLevel,
                _ => 0
            };
        }

        /// <summary>
        /// 업그레이드 레벨을 설정하고 즉시 저장한다.
        /// </summary>
        public static void SetUpgradeLevel(UpgradeType type, int level)
        {
            EnsureLoaded();
            int safeLevel = Mathf.Max(0, level);

            switch (type)
            {
                case UpgradeType.Engine:
                    _data.EngineLevel = safeLevel;
                    break;
                case UpgradeType.Breaker:
                    _data.BreakerLevel = safeLevel;
                    break;
                case UpgradeType.CargoCapacity:
                    _data.CargoLevel = safeLevel;
                    break;
            }

            SaveAndNotify();
        }

        /// <summary>
        /// 지정 업그레이드 레벨만 0으로 초기화하고 자원/골드/특수 화물은 유지한다.
        /// </summary>
        public static void ResetUpgrade(UpgradeType type)
        {
            EnsureLoaded();

            switch (type)
            {
                case UpgradeType.Engine:
                    _data.EngineLevel = 0;
                    break;
                case UpgradeType.Breaker:
                    _data.BreakerLevel = 0;
                    break;
                case UpgradeType.CargoCapacity:
                    _data.CargoLevel = 0;
                    break;
                default:
                    return;
            }

            SaveAndNotify();
        }

        /// <summary>
        /// 세 업그레이드 레벨만 한 번의 저장으로 모두 0으로 초기화한다. 소비한 자원은 환불하지 않는다.
        /// </summary>
        public static void ResetAllUpgrades()
        {
            EnsureLoaded();
            _data.EngineLevel = 0;
            _data.BreakerLevel = 0;
            _data.CargoLevel = 0;
            SaveAndNotify();
        }

        /// <summary>
        /// 현재 보유 골드를 반환한다.
        /// </summary>
        public static int GetGold()
        {
            EnsureLoaded();
            return Mathf.Max(0, _data.Gold);
        }

        /// <summary>
        /// 전시 수익 또는 판매 수익 골드를 추가한다.
        /// </summary>
        public static void AddGold(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            EnsureLoaded();
            _data.Gold = Mathf.Max(0, _data.Gold + amount);
            SaveAndNotify();
        }

        /// <summary>
        /// 향후 골드 비용 시스템이 원자적으로 사용할 수 있도록 지정 골드를 차감한다.
        /// </summary>
        public static bool TrySpendGold(int amount)
        {
            if (amount <= 0)
            {
                return true;
            }

            EnsureLoaded();
            if (_data.Gold < amount)
            {
                return false;
            }

            _data.Gold -= amount;
            SaveAndNotify();
            return true;
        }

        /// <summary>
        /// 기지 창고에 자원을 추가한다.
        /// </summary>
        public static void AddResource(string resourceId, int amount)
        {
            if (string.IsNullOrWhiteSpace(resourceId) || amount <= 0)
            {
                return;
            }

            EnsureLoaded();
            _resourceLookup.TryGetValue(resourceId, out int current);
            _resourceLookup[resourceId] = current + amount;
            SyncLookupToSerializableList();
            SaveAndNotify();
        }

        /// <summary>
        /// 여러 자원을 한 번에 창고에 추가해 디스크 저장 횟수를 줄인다.
        /// </summary>
        public static void AddResources(IReadOnlyDictionary<string, int> resources)
        {
            if (resources == null)
            {
                return;
            }

            EnsureLoaded();
            foreach (KeyValuePair<string, int> pair in resources)
            {
                if (string.IsNullOrWhiteSpace(pair.Key) || pair.Value <= 0)
                {
                    continue;
                }

                _resourceLookup.TryGetValue(pair.Key, out int current);
                _resourceLookup[pair.Key] = current + pair.Value;
            }

            SyncLookupToSerializableList();
            SaveAndNotify();
        }

        /// <summary>
        /// 기지 창고의 특정 자원 보유량을 반환한다.
        /// </summary>
        public static int GetResourceAmount(string resourceId)
        {
            EnsureLoaded();
            return !string.IsNullOrWhiteSpace(resourceId) && _resourceLookup.TryGetValue(resourceId, out int amount) ? amount : 0;
        }

        /// <summary>
        /// 비용 목록을 모두 지불할 수 있는지 확인한다.
        /// </summary>
        public static bool CanAfford(IReadOnlyList<UpgradeCatalog.ResourceCost> costs)
        {
            EnsureLoaded();
            if (costs == null)
            {
                return false;
            }

            for (int i = 0; i < costs.Count; i++)
            {
                UpgradeCatalog.ResourceCost cost = costs[i];
                if (cost?.Resource == null || GetResourceAmount(cost.Resource.Id) < cost.Amount)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 비용 목록을 원자적으로 차감한다. 부족하면 아무 것도 차감하지 않는다.
        /// </summary>
        public static bool TrySpend(IReadOnlyList<UpgradeCatalog.ResourceCost> costs)
        {
            if (!CanAfford(costs))
            {
                return false;
            }

            for (int i = 0; i < costs.Count; i++)
            {
                UpgradeCatalog.ResourceCost cost = costs[i];
                _resourceLookup[cost.Resource.Id] -= cost.Amount;
            }

            SyncLookupToSerializableList();
            SaveAndNotify();
            return true;
        }

        /// <summary>
        /// 현재 기지 자원 목록을 복사해 표시 계층에 안전하게 제공한다.
        /// </summary>
        public static IReadOnlyDictionary<string, int> GetResourceSnapshot()
        {
            EnsureLoaded();
            return new Dictionary<string, int>(_resourceLookup);
        }

        /// <summary>
        /// 정상 귀환한 얼어붙은 특수 화물을 개별 인스턴스로 기지 처리 대기열에 추가한다.
        /// </summary>
        public static void AddFrozenSpecialCargo(string definitionId, SpecialCargoKind kind, int amount)
        {
            if (string.IsNullOrWhiteSpace(definitionId) || amount <= 0)
            {
                return;
            }

            EnsureLoaded();
            for (int i = 0; i < amount; i++)
            {
                _data.SpecialCargo.Add(new SpecialCargoSaveEntry
                {
                    InstanceId = Guid.NewGuid().ToString("N"),
                    DefinitionId = definitionId,
                    Kind = kind,
                    State = SpecialCargoStorageState.Frozen,
                    Quality = 1f
                });
            }

            SaveAndNotify();
        }

        /// <summary>
        /// 기지 시스템이 안전하게 사용할 수 있도록 특수 화물 영구 상태를 복사해 반환한다.
        /// </summary>
        public static IReadOnlyList<SpecialCargoRecord> GetSpecialCargoSnapshot()
        {
            EnsureLoaded();
            List<SpecialCargoRecord> result = new(_data.SpecialCargo.Count);
            for (int i = 0; i < _data.SpecialCargo.Count; i++)
            {
                SpecialCargoSaveEntry entry = _data.SpecialCargo[i];
                if (entry == null)
                {
                    continue;
                }

                result.Add(new SpecialCargoRecord(entry.InstanceId, entry.DefinitionId, entry.Kind, entry.State, entry.Quality));
            }

            return result;
        }

        /// <summary>
        /// 해동 도중 발생한 손실을 Frozen 특수 화물의 품질 상한으로 저장해 작업 취소로 손상을 되돌리는 악용을 막는다.
        /// </summary>
        public static bool TryUpdateFrozenSpecialCargoQuality(string instanceId, float quality)
        {
            EnsureLoaded();
            SpecialCargoSaveEntry entry = FindSpecialCargo(instanceId);
            if (entry == null || entry.State != SpecialCargoStorageState.Frozen)
            {
                return false;
            }

            float clamped = Mathf.Clamp01(quality);
            if (clamped >= entry.Quality - Mathf.Epsilon)
            {
                return true;
            }

            entry.Quality = clamped;
            SaveAndNotify();
            return true;
        }

        /// <summary>
        /// 전리품 해동 완료 시 첫 발견은 전시대, 중복은 창고로 이동시키고 해동 품질을 저장한다.
        /// </summary>
        public static bool TryCompleteTrophyProcessing(string instanceId, float quality)
        {
            EnsureLoaded();
            SpecialCargoSaveEntry entry = FindSpecialCargo(instanceId);
            if (entry == null || entry.Kind != SpecialCargoKind.Trophy || entry.State != SpecialCargoStorageState.Frozen)
            {
                return false;
            }

            bool hasDisplay = false;
            for (int i = 0; i < _data.SpecialCargo.Count; i++)
            {
                SpecialCargoSaveEntry candidate = _data.SpecialCargo[i];
                if (candidate != null && candidate != entry && candidate.Kind == SpecialCargoKind.Trophy &&
                    candidate.State == SpecialCargoStorageState.Displayed &&
                    string.Equals(candidate.DefinitionId, entry.DefinitionId, StringComparison.Ordinal))
                {
                    hasDisplay = true;
                    break;
                }
            }

            entry.Quality = Mathf.Clamp01(quality);
            entry.State = hasDisplay ? SpecialCargoStorageState.Warehouse : SpecialCargoStorageState.Displayed;
            SaveAndNotify();
            return true;
        }

        /// <summary>
        /// 드릴 분해를 끝낸 거대 자원을 처리 대기열에서 제거한다. 실제 일반 자원 지급은 호출자가 함께 수행한다.
        /// </summary>
        public static bool TryConsumeProcessedGiantResource(string instanceId)
        {
            EnsureLoaded();
            for (int i = 0; i < _data.SpecialCargo.Count; i++)
            {
                SpecialCargoSaveEntry entry = _data.SpecialCargo[i];
                if (entry != null && entry.Kind == SpecialCargoKind.GiantResource && entry.State == SpecialCargoStorageState.Frozen &&
                    string.Equals(entry.InstanceId, instanceId, StringComparison.Ordinal))
                {
                    _data.SpecialCargo.RemoveAt(i);
                    SaveAndNotify();
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 선택한 창고 전리품을 같은 종류의 전시품과 교체한다. 기존 전시품은 창고로 이동한다.
        /// </summary>
        public static bool TrySwapTrophyWithDisplay(string warehouseInstanceId)
        {
            EnsureLoaded();
            SpecialCargoSaveEntry warehouse = FindSpecialCargo(warehouseInstanceId);
            if (warehouse == null || warehouse.Kind != SpecialCargoKind.Trophy || warehouse.State != SpecialCargoStorageState.Warehouse)
            {
                return false;
            }

            SpecialCargoSaveEntry displayed = null;
            for (int i = 0; i < _data.SpecialCargo.Count; i++)
            {
                SpecialCargoSaveEntry candidate = _data.SpecialCargo[i];
                if (candidate != null && candidate.Kind == SpecialCargoKind.Trophy && candidate.State == SpecialCargoStorageState.Displayed &&
                    string.Equals(candidate.DefinitionId, warehouse.DefinitionId, StringComparison.Ordinal))
                {
                    displayed = candidate;
                    break;
                }
            }

            if (displayed != null)
            {
                displayed.State = SpecialCargoStorageState.Warehouse;
            }

            warehouse.State = SpecialCargoStorageState.Displayed;
            SaveAndNotify();
            return true;
        }

        /// <summary>
        /// 창고 전리품 한 개를 판매하고 품질이 반영된 골드를 동시에 지급한다.
        /// </summary>
        public static bool TrySellWarehouseTrophy(string instanceId, int saleGold)
        {
            EnsureLoaded();
            for (int i = 0; i < _data.SpecialCargo.Count; i++)
            {
                SpecialCargoSaveEntry entry = _data.SpecialCargo[i];
                if (entry != null && entry.Kind == SpecialCargoKind.Trophy && entry.State == SpecialCargoStorageState.Warehouse &&
                    string.Equals(entry.InstanceId, instanceId, StringComparison.Ordinal))
                {
                    _data.SpecialCargo.RemoveAt(i);
                    _data.Gold = Mathf.Max(0, _data.Gold + Mathf.Max(0, saleGold));
                    SaveAndNotify();
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// POC 테스트를 위해 세이브를 완전히 초기화한다.
        /// </summary>
        public static void ResetSave()
        {
            _data = new SaveData();
            _resourceLookup = new Dictionary<string, int>(StringComparer.Ordinal);
            SaveAndNotify();
        }

        /// <summary>
        /// instanceId가 일치하는 내부 특수 화물 엔트리를 찾는다.
        /// </summary>
        private static SpecialCargoSaveEntry FindSpecialCargo(string instanceId)
        {
            if (string.IsNullOrWhiteSpace(instanceId))
            {
                return null;
            }

            for (int i = 0; i < _data.SpecialCargo.Count; i++)
            {
                SpecialCargoSaveEntry entry = _data.SpecialCargo[i];
                if (entry != null && string.Equals(entry.InstanceId, instanceId, StringComparison.Ordinal))
                {
                    return entry;
                }
            }

            return null;
        }

        /// <summary>
        /// Dictionary 캐시를 직렬화 가능한 리스트로 동기화한다.
        /// </summary>
        private static void SyncLookupToSerializableList()
        {
            _data.Resources.Clear();
            foreach (KeyValuePair<string, int> pair in _resourceLookup)
            {
                _data.Resources.Add(new ResourceSaveEntry { Id = pair.Key, Amount = pair.Value });
            }
        }

        /// <summary>
        /// 직렬화 리스트에서 빠른 조회용 Dictionary를 재구성한다.
        /// </summary>
        private static void RebuildResourceLookup()
        {
            _resourceLookup = new Dictionary<string, int>(StringComparer.Ordinal);
            if (_data.Resources == null)
            {
                _data.Resources = new List<ResourceSaveEntry>();
                return;
            }

            for (int i = 0; i < _data.Resources.Count; i++)
            {
                ResourceSaveEntry entry = _data.Resources[i];
                if (entry != null && !string.IsNullOrWhiteSpace(entry.Id))
                {
                    _resourceLookup[entry.Id] = Mathf.Max(0, entry.Amount);
                }
            }
        }

        /// <summary>
        /// 구버전 세이브나 손상된 특수 화물 값을 안전 범위로 보정한다.
        /// </summary>
        private static void SanitizeSpecialCargo()
        {
            for (int i = _data.SpecialCargo.Count - 1; i >= 0; i--)
            {
                SpecialCargoSaveEntry entry = _data.SpecialCargo[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.DefinitionId))
                {
                    _data.SpecialCargo.RemoveAt(i);
                    continue;
                }

                if (string.IsNullOrWhiteSpace(entry.InstanceId))
                {
                    entry.InstanceId = Guid.NewGuid().ToString("N");
                }

                entry.Quality = Mathf.Clamp01(entry.Quality);
            }
        }

        /// <summary>
        /// 현재 진행 데이터를 JSON 파일에 저장하고 변경 이벤트를 보낸다.
        /// </summary>
        private static void SaveAndNotify()
        {
            EnsureLoadedForSave();
            try
            {
                File.WriteAllText(GetSavePath(), JsonUtility.ToJson(_data, true));
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Icebreaker POC] Save write failed: {exception.Message}");
            }

            Changed?.Invoke();
        }

        /// <summary>
        /// ResetSave처럼 EnsureLoaded를 재귀 호출하면 안 되는 저장 경로에서 최소 데이터 구조만 보장한다.
        /// </summary>
        private static void EnsureLoadedForSave()
        {
            _data ??= new SaveData();
            _data.Resources ??= new List<ResourceSaveEntry>();
            _data.SpecialCargo ??= new List<SpecialCargoSaveEntry>();
            _resourceLookup ??= new Dictionary<string, int>(StringComparer.Ordinal);
        }

        /// <summary>
        /// 플랫폼별 persistentDataPath 아래의 POC 세이브 경로를 반환한다.
        /// </summary>
        private static string GetSavePath()
        {
            return Path.Combine(Application.persistentDataPath, SAVE_FILE_NAME);
        }
    }
}
