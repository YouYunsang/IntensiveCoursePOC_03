using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 운행 중 연료 소비와 필드 연료 자원 회복을 담당한다.
    /// </summary>
    public sealed class IcebreakerFuel : MonoBehaviour
    {
        [SerializeField, Tooltip("연료/엔진 효율 데이터입니다.")]
        private FuelConfig _config;

        [SerializeField, Tooltip("같은 GameObject의 이동 컴포넌트입니다. Reset에서 자동 연결됩니다.")]
        private IcebreakerMovement _movement;

        private float _currentFuel;
        private RunState _runState = RunState.AtBase;

        public float CurrentFuel => _currentFuel;
        public float MaxFuel => _config != null ? _config.MaxFuel : 0f;

        /// <summary>
        /// Inspector에서 같은 GameObject의 이동 컴포넌트를 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _movement = GetComponent<IcebreakerMovement>();
        }

        /// <summary>
        /// 런타임 안전을 위해 자기 컴포넌트 참조를 보완한다.
        /// </summary>
        private void Awake()
        {
            _movement ??= GetComponent<IcebreakerMovement>();
        }

        /// <summary>
        /// 런 이벤트를 구독하고 연료 충전 명령 핸들러를 등록한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.RunStarted += HandleRunStarted;
            GameplayEvents.RunStateChanged += HandleRunStateChanged;
            FuelCommandBus.Register(TryRefuel);
        }

        /// <summary>
        /// 비활성화 시 이벤트와 명령 핸들러를 정리한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.RunStarted -= HandleRunStarted;
            GameplayEvents.RunStateChanged -= HandleRunStateChanged;
            FuelCommandBus.Unregister(TryRefuel);
        }

        /// <summary>
        /// 탐험 중 추진량에 비례해 연료를 소비한다. 귀환 완료/실패 처리 중에는 소비하지 않는다.
        /// </summary>
        private void Update()
        {
            if (_runState != RunState.Exploring || _config == null || _movement == null || _currentFuel <= 0f)
            {
                return;
            }

            int engineLevel = ProgressionRuntime.GetUpgradeLevel(UpgradeType.Engine);
            float efficiency = _config.GetConsumptionMultiplier(engineLevel);
            float consumption = _movement.NormalizedThrottle * _config.MovementFuelPerSecond * efficiency * Time.deltaTime;
            if (consumption <= 0f)
            {
                return;
            }

            _currentFuel = Mathf.Max(0f, _currentFuel - consumption);
            PublishFuel();

            if (_currentFuel <= Mathf.Epsilon)
            {
                GameplayEvents.RequestRunFailure();
            }
        }

        /// <summary>
        /// 새 런 시작 시 최대 연료로 채운다.
        /// </summary>
        private void HandleRunStarted(RunStartContext context)
        {
            if (_config == null)
            {
                return;
            }

            _currentFuel = _config.MaxFuel;
            PublishFuel();
        }

        /// <summary>
        /// 현재 런 상태를 저장한다.
        /// </summary>
        private void HandleRunStateChanged(RunState state)
        {
            _runState = state;
        }

        /// <summary>
        /// 희귀 연료 픽업을 흡수해 최대치까지 연료를 회복한다.
        /// </summary>
        private bool TryRefuel(float amount)
        {
            if (_runState != RunState.Exploring || _config == null || amount <= 0f || _currentFuel >= _config.MaxFuel)
            {
                return false;
            }

            _currentFuel = Mathf.Min(_config.MaxFuel, _currentFuel + amount);
            PublishFuel();
            return true;
        }

        /// <summary>
        /// 연료 표시 계층에 현재 값을 전달한다.
        /// </summary>
        private void PublishFuel()
        {
            GameplayEvents.RaiseFuelChanged(_currentFuel, MaxFuel);
        }
    }
}
