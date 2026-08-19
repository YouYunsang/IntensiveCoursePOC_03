using UnityEngine;
#if ICEBREAKER_DOTWEEN
using DG.Tweening;
#endif

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 얼음이 제거된 거대 자원/전리품을 화물선 자석으로 회수하고 적재량이 부족하면 필드에 남긴다.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
    public sealed class SpecialCargoPickup : MonoBehaviour
    {
        [SerializeField, Tooltip("같은 GameObject의 SpriteRenderer입니다. Reset에서 자동 연결됩니다.")]
        private SpriteRenderer _renderer;

        [SerializeField, Tooltip("같은 GameObject의 Collider2D입니다. Reset에서 자동 연결됩니다.")]
        private Collider2D _collider;

        private SpecialCargoDefinition _definition;
        private SpecialDiscoveryConfig _config;
        private Vector2 _magnetTarget;
        private bool _hasMagnetTarget;
        private RunState _runState = RunState.AtBase;

        /// <summary>
        /// 같은 GameObject의 시각/충돌 컴포넌트를 Inspector에서 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _collider = GetComponent<Collider2D>();
        }

        /// <summary>
        /// 런타임 안전을 위해 자기 컴포넌트 참조만 보완한다.
        /// </summary>
        private void Awake()
        {
            _renderer ??= GetComponent<SpriteRenderer>();
            _collider ??= GetComponent<Collider2D>();
        }

        /// <summary>
        /// 화물선 자석과 런 상태/종료 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.CargoMagnetPulsed += HandleCargoMagnetPulse;
            GameplayEvents.RunStateChanged += HandleRunStateChanged;
            GameplayEvents.RunCompleted += HandleRunEnded;
            GameplayEvents.RunFailed += HandleRunEnded;
        }

        /// <summary>
        /// 비활성화 시 모든 구독을 정리한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.CargoMagnetPulsed -= HandleCargoMagnetPulse;
            GameplayEvents.RunStateChanged -= HandleRunStateChanged;
            GameplayEvents.RunCompleted -= HandleRunEnded;
            GameplayEvents.RunFailed -= HandleRunEnded;
#if ICEBREAKER_DOTWEEN
            transform.DOKill();
#endif
        }

        /// <summary>
        /// 특수 화물 정의와 회수 설정을 주입하고 레이더용 외형을 구성한다.
        /// </summary>
        public void Initialize(SpecialCargoDefinition definition, SpecialDiscoveryConfig config, Sprite sprite)
        {
            _definition = definition;
            _config = config;
            _hasMagnetTarget = false;
            _runState = RunState.Exploring;

#if ICEBREAKER_DOTWEEN
            transform.DOKill();
            transform.localScale = Vector3.one * 0.35f;
            transform.DOScale(Vector3.one * 1.15f, 0.35f).SetEase(Ease.OutBack);
#else
            transform.localScale = Vector3.one * 1.15f;
#endif

            if (_renderer != null)
            {
                _renderer.sprite = sprite != null ? sprite : PocRuntimeSpriteLibrary.Circle;
                _renderer.color = definition != null ? definition.SubjectColor : Color.white;
                _renderer.sortingOrder = 7;
            }

            if (_collider != null)
            {
                _collider.isTrigger = true;
            }
        }

        /// <summary>
        /// 자석 목표가 잡힌 탐험 중에만 화물선 방향으로 이동하고 도착하면 적재를 시도한다.
        /// </summary>
        private void Update()
        {
            if (_runState != RunState.Exploring || !_hasMagnetTarget || _definition == null || _config == null)
            {
                return;
            }

            transform.position = Vector2.MoveTowards(transform.position, _magnetTarget, _config.PickupMoveSpeed * Time.deltaTime);
            if (Vector2.Distance(transform.position, _magnetTarget) <= _config.StoreDistance)
            {
                TryStore();
            }
        }

        /// <summary>
        /// 화물선 자석 범위와 남은 적재량을 만족할 때만 특수 화물 추적을 시작한다.
        /// </summary>
        private void HandleCargoMagnetPulse(CargoMagnetPulse pulse)
        {
            if (_runState != RunState.Exploring || _definition == null)
            {
                return;
            }

            float sqrDistance = ((Vector2)transform.position - pulse.WorldPosition).sqrMagnitude;
            if (sqrDistance > pulse.Radius * pulse.Radius || _definition.UnitWeight > pulse.RemainingWeight + Mathf.Epsilon)
            {
                _hasMagnetTarget = false;
                return;
            }

            _magnetTarget = pulse.WorldPosition;
            _hasMagnetTarget = true;
        }

        /// <summary>
        /// 화물 인벤토리에 1개 저장하고 성공한 경우 필드 오브젝트를 제거한다.
        /// </summary>
        private void TryStore()
        {
            if (!CargoCommandBus.TryStore(_definition, 1))
            {
                _hasMagnetTarget = false;
                return;
            }

            Destroy(gameObject);
        }

        /// <summary>
        /// 귀환 단계에서는 신규 화물 회수를 즉시 중단한다.
        /// </summary>
        private void HandleRunStateChanged(RunState state)
        {
            _runState = state;
            if (state != RunState.Exploring)
            {
                _hasMagnetTarget = false;
            }
        }

        /// <summary>
        /// 런이 끝나면 아직 회수되지 않은 특수 화물을 제거한다.
        /// </summary>
        private void HandleRunEnded()
        {
            Destroy(gameObject);
        }
    }
}
