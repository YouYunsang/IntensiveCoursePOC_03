using System.Collections.Generic;
using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 한 런에서 획득한 일반 자원의 수량과 총 무게를 관리한다.
    /// </summary>
    public sealed class CargoInventory : MonoBehaviour
    {
        private sealed class CargoEntry
        {
            /// <summary>정적 화물 정의와 현재 적재 수량을 묶는다.</summary>
            public CargoEntry(CargoItemDefinition definition, int amount)
            {
                Definition = definition;
                Amount = amount;
            }

            public CargoItemDefinition Definition { get; }
            public int Amount { get; set; }
        }

        [SerializeField, Tooltip("화물선 최대 적재량 레벨 데이터입니다.")]
        private CargoConfig _config;

        private readonly Dictionary<string, CargoEntry> _entries = new(System.StringComparer.Ordinal);
        private float _currentWeight;
        private float _maxWeight;

        public float CurrentWeight => _currentWeight;
        public float MaxWeight => _maxWeight;
        public float RemainingWeight => Mathf.Max(0f, _maxWeight - _currentWeight);

        /// <summary>
        /// 화물 저장/버리기 명령 핸들러와 런 이벤트를 등록한다.
        /// </summary>
        private void OnEnable()
        {
            CargoCommandBus.Register(TryStore, TryDrop);
            GameplayEvents.RunStarted += HandleRunStarted;
            GameplayEvents.RunCompleted += HandleRunCompleted;
            GameplayEvents.RunFailed += HandleRunFailed;
            GameplayEvents.UpgradeChanged += HandleUpgradeChanged;
        }

        /// <summary>
        /// 비활성화 시 명령 핸들러와 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            CargoCommandBus.Unregister(TryStore, TryDrop);
            GameplayEvents.RunStarted -= HandleRunStarted;
            GameplayEvents.RunCompleted -= HandleRunCompleted;
            GameplayEvents.RunFailed -= HandleRunFailed;
            GameplayEvents.UpgradeChanged -= HandleUpgradeChanged;
        }

        /// <summary>
        /// 현재 최대 적재량 안에서 자원 수량을 추가한다.
        /// </summary>
        private bool TryStore(CargoItemDefinition definition, int amount)
        {
            if (definition == null || (definition is ResourceDefinition resource && resource.IsFuel) || amount <= 0)
            {
                return false;
            }

            float addedWeight = definition.UnitWeight * amount;
            if (_currentWeight + addedWeight > _maxWeight + Mathf.Epsilon)
            {
                return false;
            }

            if (_entries.TryGetValue(definition.Id, out CargoEntry entry))
            {
                entry.Amount += amount;
            }
            else
            {
                _entries.Add(definition.Id, new CargoEntry(definition, amount));
            }

            _currentWeight += addedWeight;
            PublishSnapshot();
            if (definition is SpecialCargoDefinition specialCargo)
            {
                GameplayEvents.RaisePocMessage($"특수 화물 확보: {specialCargo.DisplayName} / {specialCargo.UnitWeight:0.0}kg");
            }

            return true;
        }

        /// <summary>
        /// 플레이어가 선택한 기존 화물을 버려 적재 여유 공간을 만든다.
        /// </summary>
        private bool TryDrop(string resourceId, int amount)
        {
            if (string.IsNullOrWhiteSpace(resourceId) || amount <= 0 || !_entries.TryGetValue(resourceId, out CargoEntry entry))
            {
                return false;
            }

            int removed = Mathf.Min(amount, entry.Amount);
            entry.Amount -= removed;
            _currentWeight = Mathf.Max(0f, _currentWeight - entry.Definition.UnitWeight * removed);
            if (entry.Amount <= 0)
            {
                _entries.Remove(resourceId);
            }

            PublishSnapshot();
            GameplayEvents.RaisePocMessage($"{entry.Definition.DisplayName} {removed}개를 버렸습니다.");
            return true;
        }

        /// <summary>
        /// 새 런 시작 시 런 전용 화물을 비우고 현재 업그레이드의 최대 무게를 적용한다.
        /// </summary>
        private void HandleRunStarted(RunStartContext context)
        {
            _entries.Clear();
            _currentWeight = 0f;
            RefreshMaxWeight();
            PublishSnapshot();
        }

        /// <summary>
        /// 정상 귀환 시 런 화물을 기지 영구 창고로 정산한다.
        /// </summary>
        private void HandleRunCompleted()
        {
            Dictionary<string, int> settlement = new(System.StringComparer.Ordinal);
            foreach (KeyValuePair<string, CargoEntry> pair in _entries)
            {
                CargoEntry entry = pair.Value;
                if (entry.Definition is SpecialCargoDefinition specialCargo)
                {
                    ProgressionRuntime.AddFrozenSpecialCargo(specialCargo.Id, specialCargo.Kind, entry.Amount);
                    continue;
                }

                settlement[pair.Key] = entry.Amount;
            }

            if (settlement.Count > 0)
            {
                ProgressionRuntime.AddResources(settlement);
            }

            _entries.Clear();
            _currentWeight = 0f;
            PublishSnapshot();
        }

        /// <summary>
        /// POC 실패 규칙에 따라 해당 런에서 획득한 자원을 전부 잃는다.
        /// </summary>
        private void HandleRunFailed()
        {
            _entries.Clear();
            _currentWeight = 0f;
            PublishSnapshot();
        }

        /// <summary>
        /// 적재량 업그레이드가 바뀌면 최대 무게를 즉시 갱신한다.
        /// </summary>
        private void HandleUpgradeChanged(UpgradeType type, int newLevel)
        {
            if (type == UpgradeType.CargoCapacity)
            {
                RefreshMaxWeight();
                PublishSnapshot();
            }
        }

        /// <summary>
        /// 현재 영구 업그레이드 레벨에서 최대 적재량을 계산한다.
        /// </summary>
        private void RefreshMaxWeight()
        {
            int cargoLevel = ProgressionRuntime.GetUpgradeLevel(UpgradeType.CargoCapacity);
            _maxWeight = _config != null ? _config.GetMaxWeight(cargoLevel) : 0f;
        }

        /// <summary>
        /// mutable 내부 Dictionary 대신 읽기 전용 복사본을 이벤트로 전달한다.
        /// </summary>
        private void PublishSnapshot()
        {
            Dictionary<string, int> counts = new(System.StringComparer.Ordinal);
            foreach (KeyValuePair<string, CargoEntry> pair in _entries)
            {
                counts[pair.Key] = pair.Value.Amount;
            }

            GameplayEvents.RaiseCargoChanged(new CargoSnapshot(_currentWeight, _maxWeight, counts));
        }
    }
}
