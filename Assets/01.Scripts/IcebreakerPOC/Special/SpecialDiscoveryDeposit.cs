using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 얼어붙은 특수 발견물의 외부 얼음 파괴를 감지해 실제 회수 가능한 거대 자원/전리품을 필드에 남긴다.
    /// </summary>
    [RequireComponent(typeof(LargeIceChunk))]
    public sealed class SpecialDiscoveryDeposit : MonoBehaviour
    {
        [SerializeField, Tooltip("같은 GameObject의 대형 빙하 컴포넌트입니다. Reset에서 자동 연결됩니다.")]
        private LargeIceChunk _iceChunk;

        private SpecialCargoDefinition _definition;
        private SpecialDiscoveryConfig _config;
        private Sprite _pickupSprite;

        /// <summary>
        /// 같은 GameObject의 LargeIceChunk를 Inspector에서 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _iceChunk = GetComponent<LargeIceChunk>();
        }

        /// <summary>
        /// 런타임 안전을 위해 자기 컴포넌트 참조를 보완한다.
        /// </summary>
        private void Awake()
        {
            _iceChunk ??= GetComponent<LargeIceChunk>();
        }

        /// <summary>
        /// 외부 얼음 파괴 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            if (_iceChunk != null)
            {
                _iceChunk.Broken += HandleBroken;
            }
        }

        /// <summary>
        /// 비활성화 시 파괴 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            if (_iceChunk != null)
            {
                _iceChunk.Broken -= HandleBroken;
            }
        }

        /// <summary>
        /// 절차 생성기가 특수 화물 정의와 회수 연출 데이터를 주입한다.
        /// </summary>
        public void Initialize(SpecialCargoDefinition definition, SpecialDiscoveryConfig config, Sprite pickupSprite)
        {
            _definition = definition;
            _config = config;
            _pickupSprite = pickupSprite;
        }

        /// <summary>
        /// 외부 얼음이 완전히 깨지면 원본 얼음과 분리된 특수 화물 픽업을 생성한다.
        /// </summary>
        private void HandleBroken()
        {
            if (_definition == null || _config == null)
            {
                return;
            }

            GameObject pickup = new($"SpecialCargo_{_definition.DisplayName}", typeof(SpriteRenderer), typeof(CircleCollider2D), typeof(SpecialCargoPickup), typeof(RadarTarget));
            pickup.transform.position = transform.position;
            pickup.transform.localScale = Vector3.one * 1.15f;

            SpecialCargoPickup specialPickup = pickup.GetComponent<SpecialCargoPickup>();
            specialPickup.Initialize(_definition, _config, _pickupSprite);

            RadarTarget radarTarget = pickup.GetComponent<RadarTarget>();
            radarTarget.Initialize(
                _definition.Kind == SpecialCargoKind.Trophy ? RadarTargetCategory.Trophy : RadarTargetCategory.GiantResource,
                RadarTargetPrecision.ExactPosition);

            GameplayEvents.RaisePocMessage($"{_definition.DisplayName}의 외부 얼음을 제거했습니다. 자원선이 접근하면 적재합니다.");
        }
    }
}
