using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 런과 기지 사이에 유지되는 영구 진행 데이터를 순수 런타임 모델로 관리한다.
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
        private sealed class SaveData
        {
            [SerializeField] private int _engineLevel;
            [SerializeField] private int _breakerLevel;
            [SerializeField] private int _cargoLevel;
            [SerializeField] private int _gold;
            [SerializeField] private List<ResourceSaveEntry> _resources = new();

            public int EngineLevel { get => _engineLevel; set => _engineLevel = value; }
            public int BreakerLevel { get => _breakerLevel; set => _breakerLevel = value; }
            public int CargoLevel { get => _cargoLevel; set => _cargoLevel = value; }
            public int Gold { get => _gold; set => _gold = value; }
            public List<ResourceSaveEntry> Resources { get => _resources; set => _resources = value; }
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
        /// 세이브가 아직 로드되지 않았다면 파일에서 읽고 조회 캐시를 구성한다.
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
            RebuildResourceLookup();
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
        /// POC 테스트를 위해 세이브를 완전히 초기화한다.
        /// </summary>
        public static void ResetSave()
        {
            _data = new SaveData();
            _resourceLookup = new Dictionary<string, int>();
            SaveAndNotify();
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
        /// 현재 진행 데이터를 JSON 파일에 저장하고 변경 이벤트를 보낸다.
        /// </summary>
        private static void SaveAndNotify()
        {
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
        /// 플랫폼별 persistentDataPath 아래의 POC 세이브 경로를 반환한다.
        /// </summary>
        private static string GetSavePath()
        {
            return Path.Combine(Application.persistentDataPath, SAVE_FILE_NAME);
        }
    }
}
