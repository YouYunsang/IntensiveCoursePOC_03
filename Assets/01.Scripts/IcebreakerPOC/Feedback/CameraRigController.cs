using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 쇄빙선 GameObject를 직접 참조하지 않고 포즈 이벤트를 받아 카메라 리그를 부드럽게 추종한다.
    /// </summary>
    public sealed class CameraRigController : MonoBehaviour
    {
        [SerializeField, Tooltip("카메라 추종 부드러움 데이터입니다.")]
        private FeedbackConfig _config;

        private Vector2 _targetPosition;
        private Vector2 _velocity;
        private bool _hasTarget;

        /// <summary>
        /// 쇄빙선 포즈 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.ShipPoseChanged += HandleShipPoseChanged;
        }

        /// <summary>
        /// 비활성화 시 포즈 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.ShipPoseChanged -= HandleShipPoseChanged;
        }

        /// <summary>
        /// 다른 시스템에서 받은 쇄빙선 위치 값을 추종 목표로 저장한다.
        /// </summary>
        private void HandleShipPoseChanged(Vector2 position, Vector2 forward)
        {
            _targetPosition = position;
            _hasTarget = true;
        }

        /// <summary>
        /// 모든 이동이 끝난 뒤 카메라 리그를 SmoothDamp로 갱신한다.
        /// </summary>
        private void LateUpdate()
        {
            if (!_hasTarget || _config == null)
            {
                return;
            }

            Vector2 current = transform.position;
            Vector2 next = Vector2.SmoothDamp(current, _targetPosition, ref _velocity, _config.FollowSmoothTime);
            transform.position = new Vector3(next.x, next.y, transform.position.z);
        }
    }
}
