using System;
using UnityEngine;
#if ICEBREAKER_DOTWEEN
using DG.Tweening;
#endif

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 빙하에서 튀어나온 뒤 잠시 흩어지고 화물선 자석에 빨려 들어가는 비충돌 필드 자원 한 개를 표현한다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
    public sealed class ResourcePickup : MonoBehaviour
    {
        [SerializeField, Tooltip("같은 GameObject의 Rigidbody2D입니다. Reset에서 자동 연결됩니다.")]
        private Rigidbody2D _rigidbody;

        [SerializeField, Tooltip("같은 GameObject의 SpriteRenderer입니다. Reset에서 자동 연결됩니다.")]
        private SpriteRenderer _renderer;

        // 현재 픽업이 표현하는 자원 정적 데이터다.
        private ResourceDefinition _definition;
        // 산개/자석 이동에 사용할 화물 설정이다.
        private CargoConfig _cargoConfig;
        // 소비 후 현재 인스턴스를 원래 풀로 반환하는 콜백이다.
        private Action<ResourcePickup> _returnToPool;
        // 픽업의 명시적인 현재 생명주기 상태다.
        private ResourcePickupState _state = ResourcePickupState.Inactive;
        // 산개 상태가 종료될 때까지 남은 시간이다.
        private float _scatterTimeRemaining;
        // 자석에 끌릴 때 추적할 화물선 위치다.
        private Vector2 _magnetTarget;
        // 현재 유효한 자석 목표가 있는지 나타낸다.
        private bool _hasMagnetTarget;

        public ResourcePickupState State => _state;

        /// <summary>
        /// Inspector에서 같은 GameObject의 필수 컴포넌트를 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _rigidbody = GetComponent<Rigidbody2D>();
            _renderer = GetComponent<SpriteRenderer>();
        }

        /// <summary>
        /// 런타임 안전을 위해 누락된 자기 컴포넌트 참조만 보완한다.
        /// </summary>
        private void Awake()
        {
            _rigidbody ??= GetComponent<Rigidbody2D>();
            _renderer ??= GetComponent<SpriteRenderer>();
        }

        /// <summary>
        /// 활성화 시 화물선 자석 펄스와 런 종료 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.CargoMagnetPulsed += HandleCargoMagnetPulse;
            GameplayEvents.RunStateChanged += HandleRunStateChanged;
            GameplayEvents.RunFailed += HandleRunEnded;
            GameplayEvents.RunCompleted += HandleRunEnded;
        }

        /// <summary>
        /// 비활성화 시 모든 이벤트 구독을 정리한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.CargoMagnetPulsed -= HandleCargoMagnetPulse;
            GameplayEvents.RunStateChanged -= HandleRunStateChanged;
            GameplayEvents.RunFailed -= HandleRunEnded;
            GameplayEvents.RunCompleted -= HandleRunEnded;
        }

        /// <summary>
        /// 풀에서 꺼낸 픽업을 새 자원 파편으로 초기화하고 충돌 없이 주변으로 튕겨낸다.
        /// </summary>
        public void Spawn(ResourceDefinition definition, CargoConfig cargoConfig, Sprite sprite, Vector2 position, Vector2 impulse, Action<ResourcePickup> returnToPool)
        {
            _definition = definition;
            _cargoConfig = cargoConfig;
            _returnToPool = returnToPool;
            _state = ResourcePickupState.Scattering;
            _scatterTimeRemaining = cargoConfig != null ? cargoConfig.ScatterDuration : 0f;
            _hasMagnetTarget = false;

            transform.position = position;
            gameObject.SetActive(true);
#if ICEBREAKER_DOTWEEN
            transform.DOKill();
            transform.localScale = Vector3.one * 0.35f;
            transform.DOScale(Vector3.one, Mathf.Max(0.05f, _scatterTimeRemaining)).SetEase(Ease.OutBack);
#else
            transform.localScale = Vector3.one;
#endif

            if (_renderer != null)
            {
                _renderer.sprite = sprite != null ? sprite : PocRuntimeSpriteLibrary.Circle;
                _renderer.color = definition != null ? definition.DebugColor : Color.white;
            }

            if (_rigidbody != null)
            {
                _rigidbody.simulated = true;
                _rigidbody.bodyType = RigidbodyType2D.Dynamic;
                _rigidbody.linearVelocity = Vector2.zero;
                _rigidbody.angularVelocity = 0f;
                _rigidbody.AddForce(impulse, ForceMode2D.Impulse);
            }
        }

        /// <summary>
        /// 흩어짐 시간이 끝나면 충돌 없는 대기 상태로 고정해 불필요한 물리 계산을 줄인다.
        /// </summary>
        private void Update()
        {
            if (_state != ResourcePickupState.Scattering)
            {
                return;
            }

            _scatterTimeRemaining -= Time.deltaTime;
            if (_scatterTimeRemaining > 0f)
            {
                return;
            }

            _state = ResourcePickupState.WaitingForMagnet;
            EnterWaitingMotionState();
        }

        /// <summary>
        /// 자석에 잡힌 상태에서는 충돌 없이 화물선 위치를 따라 이동한다.
        /// </summary>
        private void FixedUpdate()
        {
            if (_state != ResourcePickupState.Attracting || !_hasMagnetTarget || _cargoConfig == null)
            {
                return;
            }

            Vector2 current = transform.position;
            Vector2 next = Vector2.MoveTowards(current, _magnetTarget, _cargoConfig.MagnetSpeed * Time.fixedDeltaTime);
            if (_rigidbody != null)
            {
                _rigidbody.MovePosition(next);
            }
            else
            {
                transform.position = next;
            }

            if (Vector2.Distance(next, _magnetTarget) <= _cargoConfig.StoreDistance)
            {
                TryConsume();
            }
        }

        /// <summary>
        /// 화물선이 방송한 현재 위치/용량을 검사해 자석 흡수 상태로 전환하거나 목표 위치를 갱신한다.
        /// </summary>
        private void HandleCargoMagnetPulse(CargoMagnetPulse pulse)
        {
            if ((_state != ResourcePickupState.WaitingForMagnet && _state != ResourcePickupState.Attracting) || _definition == null || _cargoConfig == null)
            {
                return;
            }

            float sqrDistance = ((Vector2)transform.position - pulse.WorldPosition).sqrMagnitude;
            if (sqrDistance > pulse.Radius * pulse.Radius)
            {
                if (_state == ResourcePickupState.Attracting)
                {
                    _state = ResourcePickupState.WaitingForMagnet;
                    _hasMagnetTarget = false;
                    EnterWaitingMotionState();
                }

                return;
            }

            bool canAttract = _definition.IsFuel || _definition.UnitWeight <= pulse.RemainingWeight + Mathf.Epsilon;
            if (!canAttract)
            {
                return;
            }

            _magnetTarget = pulse.WorldPosition;
            _hasMagnetTarget = true;
            if (_state != ResourcePickupState.Attracting)
            {
                _state = ResourcePickupState.Attracting;
                EnterAttractingMotionState();
            }
        }

        /// <summary>
        /// 귀환 확정 시 진행 중인 자석 흡수를 취소해 귀환 중 신규 자원 적재를 막는다.
        /// </summary>
        private void HandleRunStateChanged(RunState state)
        {
            if (state != RunState.Returning || _state != ResourcePickupState.Attracting)
            {
                return;
            }

            _state = ResourcePickupState.WaitingForMagnet;
            _hasMagnetTarget = false;
            EnterWaitingMotionState();
        }

        /// <summary>
        /// 도착한 픽업을 연료 또는 화물 시스템에 전달하고 성공하면 풀로 반환한다.
        /// </summary>
        private void TryConsume()
        {
            if (_definition == null)
            {
                ReturnToPool();
                return;
            }

            bool consumed = _definition.IsFuel
                ? FuelCommandBus.TryRefuel(_definition.FuelRestoreAmount)
                : CargoCommandBus.TryStore(_definition, 1);

            if (consumed)
            {
                ReturnToPool();
            }
            else
            {
                _state = ResourcePickupState.WaitingForMagnet;
                _hasMagnetTarget = false;
                EnterWaitingMotionState();
            }
        }

        /// <summary>
        /// 자석 대기 중 픽업을 Kinematic으로 고정해 선박/빙하/다른 픽업과 물리 충돌하지 않게 한다.
        /// </summary>
        private void EnterWaitingMotionState()
        {
            if (_rigidbody == null)
            {
                return;
            }

            _rigidbody.simulated = true;
            _rigidbody.linearVelocity = Vector2.zero;
            _rigidbody.angularVelocity = 0f;
            _rigidbody.bodyType = RigidbodyType2D.Kinematic;
        }

        /// <summary>
        /// 자석 흡수 중에는 Kinematic MovePosition으로만 이동하도록 상태를 정리한다.
        /// </summary>
        private void EnterAttractingMotionState()
        {
            if (_rigidbody == null)
            {
                return;
            }

            _rigidbody.simulated = true;
            _rigidbody.linearVelocity = Vector2.zero;
            _rigidbody.angularVelocity = 0f;
            _rigidbody.bodyType = RigidbodyType2D.Kinematic;
        }

        /// <summary>
        /// 런 종료 시 남아 있는 모든 픽업을 즉시 풀로 반환한다.
        /// </summary>
        private void HandleRunEnded()
        {
            ReturnToPool();
        }

        /// <summary>
        /// 현재 픽업을 비활성화하고 재사용 풀로 되돌린다.
        /// </summary>
        private void ReturnToPool()
        {
            if (_state == ResourcePickupState.Inactive)
            {
                return;
            }

            _state = ResourcePickupState.Inactive;
#if ICEBREAKER_DOTWEEN
            transform.DOKill();
#endif
            transform.localScale = Vector3.one;
            _definition = null;
            _hasMagnetTarget = false;
            if (_rigidbody != null)
            {
                _rigidbody.linearVelocity = Vector2.zero;
                _rigidbody.angularVelocity = 0f;
                _rigidbody.simulated = false;
            }

            gameObject.SetActive(false);
            _returnToPool?.Invoke(this);
        }
    }
}
