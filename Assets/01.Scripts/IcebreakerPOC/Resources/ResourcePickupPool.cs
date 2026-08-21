using System.Collections.Generic;
using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 자원 파편 Instantiate/Destroy 반복을 피하기 위해 비충돌 픽업 GameObject를 재사용한다.
    /// </summary>
    public sealed class ResourcePickupPool : MonoBehaviour
    {
        // 런 시드에서 자원 산개용 독립 난수 시드를 만들 때 사용하는 소수 배율이다.
        private const int RANDOM_SEED_MULTIPLIER = 7919;
        // 다른 난수 스트림과 충돌하지 않게 하는 고정 salt다.
        private const int RANDOM_SEED_SALT = 0x2A71C3;

        [SerializeField, Tooltip("자원 흡수/산개/풀 크기 설정입니다.")]
        private CargoConfig _cargoConfig;

        [SerializeField, Tooltip("POC 자원 파편에 공통으로 사용할 Sprite입니다.")]
        private Sprite _pickupSprite;

        // 즉시 재사용 가능한 비활성 픽업 스택이다.
        private readonly Stack<ResourcePickup> _available = new();
        // 최대 풀 크기 판단과 전체 인스턴스 수 추적에 사용하는 목록이다.
        private readonly List<ResourcePickup> _all = new();
        // 런 시드 기반 자원 산개 방향 난수 생성기다.
        private System.Random _random = new();

        /// <summary>
        /// 시작 시 설정된 수만큼 비충돌 픽업을 미리 생성한다.
        /// </summary>
        private void Awake()
        {
            if (_cargoConfig == null)
            {
                return;
            }

            if (_pickupSprite == null)
            {
                _pickupSprite = PocRuntimeSpriteLibrary.Circle;
            }

            for (int i = 0; i < _cargoConfig.InitialPickupPoolSize; i++)
            {
                ResourcePickup pickup = CreatePickup();
                if (pickup != null)
                {
                    _available.Push(pickup);
                }
            }
        }

        /// <summary>
        /// 런 시드와 자원 방출 요청 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.RunStarted += HandleRunStarted;
            GameplayEvents.ResourceBurstRequested += HandleResourceBurstRequested;
        }

        /// <summary>
        /// 비활성화 시 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.RunStarted -= HandleRunStarted;
            GameplayEvents.ResourceBurstRequested -= HandleResourceBurstRequested;
        }

        /// <summary>
        /// 런마다 동일 시드에서 재현 가능한 산개 방향 난수 스트림을 구성한다.
        /// </summary>
        private void HandleRunStarted(RunStartContext context)
        {
            _random = new System.Random(unchecked(context.Seed * RANDOM_SEED_MULTIPLIER) ^ RANDOM_SEED_SALT);
        }

        /// <summary>
        /// 요청된 수량만큼 풀에서 자원 파편을 꺼내 주변으로 흩뿌린다.
        /// </summary>
        private void HandleResourceBurstRequested(ResourceBurstRequest request)
        {
            if (request.Definition == null || request.Amount <= 0 || _cargoConfig == null)
            {
                return;
            }

            for (int i = 0; i < request.Amount; i++)
            {
                ResourcePickup pickup = GetPickup();
                if (pickup == null)
                {
                    break;
                }

                float angle = (float)(_random.NextDouble() * Mathf.PI * 2f);
                float magnitude = _cargoConfig.ScatterImpulse * Mathf.Lerp(0.65f, 1f, (float)_random.NextDouble());
                Vector2 impulse = new(Mathf.Cos(angle) * magnitude, Mathf.Sin(angle) * magnitude);
                pickup.Spawn(request.Definition, _cargoConfig, _pickupSprite, request.WorldPosition, impulse, ReturnPickup);
            }
        }

        /// <summary>
        /// 사용 가능한 픽업을 반환하고, 필요하면 최대 풀 크기까지 확장한다.
        /// </summary>
        private ResourcePickup GetPickup()
        {
            if (_available.Count > 0)
            {
                return _available.Pop();
            }

            if (_cargoConfig != null && _all.Count < _cargoConfig.MaxPickupPoolSize)
            {
                return CreatePickup();
            }

            GameplayEvents.RaisePocMessage("자원 픽업 풀의 최대 개수에 도달했습니다. 자원선 설정의 픽업 풀 최대 크기를 조정하세요.");
            return null;
        }

        /// <summary>
        /// 선박과 길을 막지 않는 비충돌 자원 픽업을 풀의 자식으로 생성한다.
        /// </summary>
        private ResourcePickup CreatePickup()
        {
            GameObject instance = new("ResourcePickup");
            instance.transform.SetParent(transform, false);

            SpriteRenderer renderer = instance.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 20;

            Rigidbody2D rigidbody = instance.AddComponent<Rigidbody2D>();
            rigidbody.gravityScale = 0f;
            rigidbody.linearDamping = 3f;
            rigidbody.angularDamping = 3f;
            rigidbody.collisionDetectionMode = CollisionDetectionMode2D.Discrete;

            ResourcePickup pickup = instance.AddComponent<ResourcePickup>();
            instance.SetActive(false);
            _all.Add(pickup);
            return pickup;
        }

        /// <summary>
        /// 소비가 끝난 픽업을 재사용 스택에 반환한다.
        /// </summary>
        private void ReturnPickup(ResourcePickup pickup)
        {
            if (pickup != null)
            {
                _available.Push(pickup);
            }
        }
    }
}
