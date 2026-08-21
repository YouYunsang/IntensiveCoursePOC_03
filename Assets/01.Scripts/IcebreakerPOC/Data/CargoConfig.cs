using System;
using System.Collections.Generic;
using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 화물선 레벨별 최대 적재량과 자석/추종 공통 수치를 정의한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Icebreaker POC/Config/Cargo", fileName = "CargoConfig")]
    public sealed class CargoConfig : ScriptableObject
    {
        [Serializable]
        public sealed class CapacityLevelStats
        {
            [SerializeField, Min(1f), Tooltip("해당 업그레이드 레벨의 최대 적재 무게입니다.")]
            private float _maxWeight = 100f;

            public float MaxWeight => _maxWeight;
        }

        [SerializeField, Tooltip("화물 적재량 업그레이드 레벨 0부터 순서대로 최대 무게를 정의합니다.")]
        private List<CapacityLevelStats> _capacityLevels = new();

        [Header("Follow")]
        [SerializeField, Min(0.1f), Tooltip("쇄빙선이 남기는 추종 경로 샘플 간 최소 거리입니다.")]
        private float _pathSampleDistance = 0.6f;

        [SerializeField, Min(0.1f), Tooltip("화물선이 쇄빙선 뒤에 남겨둘 목표 경로 거리입니다.")]
        private float _followDistance = 4f;

        [SerializeField, Min(0.1f), Tooltip("화물선 기본 이동 속도입니다.")]
        private float _followSpeed = 5.5f;

        [SerializeField, Min(1f), Tooltip("쇄빙선과 너무 멀어진 경우 사용할 최대 추격 속도 배율입니다.")]
        private float _catchUpSpeedMultiplier = 1.6f;

        [SerializeField, Min(0.1f), Tooltip("이 거리 이상 쇄빙선과 벌어지면 추격 보정을 강화합니다.")]
        private float _catchUpDistance = 8f;

        [SerializeField, Min(0.1f), Tooltip("이 거리 이상 완전히 이탈하면 개척 경로 위 안전 지점으로 복구합니다.")]
        private float _recoveryDistance = 18f;

        [Header("Magnet")]
        [SerializeField, Min(0.1f), Tooltip("자원 파편을 끌어당기는 반경입니다.")]
        private float _magnetRadius = 9.5f;

        [SerializeField, Min(0.1f), Tooltip("자원 파편이 화물선으로 빨려 들어가는 기본 속도입니다.")]
        private float _magnetSpeed = 14f;

        [SerializeField, Min(0.01f), Tooltip("자원 파편이 이 거리 안에 들어오면 적재를 시도합니다.")]
        private float _storeDistance = 0.35f;

        [Header("Pickup Scatter")]
        [SerializeField, Min(0f), Tooltip("자원 빙하 파괴 직후 파편이 주변으로 튀는 기본 충격량입니다.")]
        private float _scatterImpulse = 2.8f;

        [SerializeField, Min(0f), Tooltip("자원 파편이 바닥에 흩어진 상태를 유지한 뒤 자석에 반응하기까지의 시간입니다.")]
        private float _scatterDuration = 0.45f;

        [SerializeField, Min(1), Tooltip("플레이 시작 시 미리 생성해 둘 자원 픽업 개수입니다.")]
        private int _initialPickupPoolSize = 128;

        [SerializeField, Min(1), Tooltip("동시에 유지할 수 있는 자원 픽업 최대 개수입니다.")]
        private int _maxPickupPoolSize = 384;

        /// <summary>
        /// 화물 업그레이드 레벨에 맞는 최대 무게를 반환한다.
        /// </summary>
        public float GetMaxWeight(int level)
        {
            if (_capacityLevels == null || _capacityLevels.Count == 0)
            {
                return 100f;
            }

            return _capacityLevels[Mathf.Clamp(level, 0, _capacityLevels.Count - 1)].MaxWeight;
        }

        public float PathSampleDistance => _pathSampleDistance;
        public float FollowDistance => _followDistance;
        public float FollowSpeed => _followSpeed;
        public float CatchUpSpeedMultiplier => _catchUpSpeedMultiplier;
        public float CatchUpDistance => _catchUpDistance;
        public float RecoveryDistance => _recoveryDistance;
        public float MagnetRadius => _magnetRadius;
        public float MagnetSpeed => _magnetSpeed;
        public float StoreDistance => _storeDistance;
        public float ScatterImpulse => _scatterImpulse;
        public float ScatterDuration => _scatterDuration;
        public int InitialPickupPoolSize => _initialPickupPoolSize;
        public int MaxPickupPoolSize => _maxPickupPoolSize;
        public int MaxCapacityLevel => Mathf.Max(0, (_capacityLevels?.Count ?? 1) - 1);
    }
}
