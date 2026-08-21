using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 하나의 자원 지대를 대표하는 레이더 신호를 관리하고 모든 블럭이 파괴되면 신호를 제거한다.
    /// </summary>
    [RequireComponent(typeof(RadarTarget), typeof(CircleCollider2D))]
    public sealed class ResourceDepositClusterRuntime : MonoBehaviour
    {
        [SerializeField, Tooltip("이 런타임 자원 지대를 구분하는 임시 식별자입니다.")]
        private int _runtimeClusterId;

        [SerializeField, Min(1), Tooltip("현재 남아 있는 자원 빙하 블럭 수입니다.")]
        private int _remainingBlocks = 1;

        /// <summary>
        /// 생성기가 런타임 지대 식별자와 현재 남은 블럭 수를 주입한다.
        /// </summary>
        public void Initialize(int runtimeClusterId, int remainingBlocks)
        {
            _runtimeClusterId = runtimeClusterId;
            _remainingBlocks = Mathf.Max(1, remainingBlocks);
        }

        /// <summary>
        /// 개별 자원 블럭 파괴 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.ResourceDepositBlockDestroyed += HandleBlockDestroyed;
        }

        /// <summary>
        /// 비활성화 시 자원 블럭 파괴 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.ResourceDepositBlockDestroyed -= HandleBlockDestroyed;
        }

        /// <summary>
        /// 자신의 지대에 속한 블럭이 파괴되면 남은 수를 감소시키고 마지막 블럭에서 레이더 루트를 제거한다.
        /// </summary>
        private void HandleBlockDestroyed(int runtimeClusterId)
        {
            if (runtimeClusterId != _runtimeClusterId)
            {
                return;
            }

            _remainingBlocks = Mathf.Max(0, _remainingBlocks - 1);
            if (_remainingBlocks <= 0)
            {
                Destroy(gameObject);
            }
        }
    }
}
