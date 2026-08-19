using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 쇄빙선의 관성 기반 이동 수치를 보관한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Icebreaker POC/Config/Ship Movement", fileName = "ShipMovementConfig")]
    public sealed class ShipMovementConfig : ScriptableObject
    {
        [SerializeField, Min(0.1f), Tooltip("최대 전진 속도입니다.")]
        private float _maxForwardSpeed = 8f;

        [SerializeField, Min(0.1f), Tooltip("최대 후진 속도입니다.")]
        private float _maxReverseSpeed = 3f;

        [SerializeField, Min(0.1f), Tooltip("추진 입력 중 목표 속도에 도달하는 가속도입니다.")]
        private float _acceleration = 5f;

        [SerializeField, Min(0.1f), Tooltip("추진 입력이 없을 때 감속하는 속도입니다.")]
        private float _deceleration = 2.5f;

        [SerializeField, Min(1f), Tooltip("최대 선회 속도(도/초)입니다.")]
        private float _turnSpeed = 115f;

        [SerializeField, Range(0f, 1f), Tooltip("정지 상태에서도 허용할 선회 비율입니다.")]
        private float _stationaryTurnFactor = 0.35f;

        [SerializeField, Range(0f, 20f), Tooltip("옆으로 미끄러지는 속도를 얼마나 빠르게 줄일지 결정합니다.")]
        private float _lateralGrip = 6f;

        [SerializeField, Range(0f, 20f), Tooltip("목표 전후 속도에 현재 Rigidbody 속도를 얼마나 빠르게 맞출지 결정합니다.")]
        private float _velocityResponse = 5f;

        public float MaxForwardSpeed => _maxForwardSpeed;
        public float MaxReverseSpeed => _maxReverseSpeed;
        public float Acceleration => _acceleration;
        public float Deceleration => _deceleration;
        public float TurnSpeed => _turnSpeed;
        public float StationaryTurnFactor => _stationaryTurnFactor;
        public float LateralGrip => _lateralGrip;
        public float VelocityResponse => _velocityResponse;
    }
}
