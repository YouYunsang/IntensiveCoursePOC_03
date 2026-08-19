using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 화물선 위치와 현재 적재 여유를 값으로 브로드캐스트해 픽업이 직접 화물선을 참조하지 않게 한다.
    /// </summary>
    public sealed class CargoMagnetEmitter : MonoBehaviour
    {
        [SerializeField, Tooltip("자석 반경 데이터입니다.")]
        private CargoConfig _config;

        [SerializeField, Tooltip("같은 GameObject의 화물 인벤토리입니다. Reset에서 자동 연결됩니다.")]
        private CargoInventory _inventory;

        private RunState _runState = RunState.AtBase;

        /// <summary>
        /// Inspector에서 같은 GameObject의 화물 인벤토리를 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _inventory = GetComponent<CargoInventory>();
        }

        /// <summary>
        /// 런타임 안전을 위해 누락된 자기 컴포넌트 참조를 보완한다.
        /// </summary>
        private void Awake()
        {
            _inventory ??= GetComponent<CargoInventory>();
        }

        /// <summary>
        /// 런 상태 변경 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.RunStateChanged += HandleRunStateChanged;
        }

        /// <summary>
        /// 비활성화 시 런 상태 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.RunStateChanged -= HandleRunStateChanged;
        }

        /// <summary>
        /// 탐험 중 물리 틱마다 현재 자석 위치와 적재 여유를 알린다.
        /// </summary>
        private void FixedUpdate()
        {
            if (_runState != RunState.Exploring || _config == null || _inventory == null)
            {
                return;
            }

            GameplayEvents.RaiseCargoMagnetPulse(new CargoMagnetPulse(transform.position, _config.MagnetRadius, _inventory.RemainingWeight));
        }

        /// <summary>
        /// 현재 런 상태를 저장한다.
        /// </summary>
        private void HandleRunStateChanged(RunState state)
        {
            _runState = state;
        }
    }
}
