using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 자원 빙하가 파괴될 때 여러 개의 자원 픽업 방출을 요청한다.
    /// </summary>
    [RequireComponent(typeof(LargeIceChunk))]
    public sealed class ResourceDeposit : MonoBehaviour
    {
        [SerializeField, Tooltip("이 빙하 지대가 제공하는 자원 종류입니다.")]
        private ResourceDefinition _resource;

        [SerializeField, Min(1), Tooltip("파괴 시 방출할 자원 개수입니다.")]
        private int _yieldAmount = 3;

        [SerializeField, Tooltip("같은 GameObject의 대형 빙하 컴포넌트입니다. Reset에서 자동 연결됩니다.")]
        private LargeIceChunk _iceChunk;

        /// <summary>
        /// Inspector에서 같은 GameObject의 LargeIceChunk를 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _iceChunk = GetComponent<LargeIceChunk>();
        }

        /// <summary>
        /// 런타임 안전을 위해 누락된 자기 컴포넌트 참조를 보완한다.
        /// </summary>
        private void Awake()
        {
            _iceChunk ??= GetComponent<LargeIceChunk>();
        }

        /// <summary>
        /// 대형 빙하 파괴 이벤트를 구독한다.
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
        /// 절차 생성기가 자원 종류와 수량을 주입한다.
        /// </summary>
        public void Initialize(ResourceDefinition resource, int yieldAmount)
        {
            _resource = resource;
            _yieldAmount = Mathf.Max(1, yieldAmount);
        }

        /// <summary>
        /// 빙하가 완전히 깨진 순간 주변 자원 파편 생성을 요청한다.
        /// </summary>
        private void HandleBroken()
        {
            if (_resource == null)
            {
                return;
            }

            GameplayEvents.RaiseResourceBurstRequested(new ResourceBurstRequest(_resource, _yieldAmount, transform.position));
        }
    }
}
