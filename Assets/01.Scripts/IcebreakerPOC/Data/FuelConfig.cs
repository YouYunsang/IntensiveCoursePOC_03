using System;
using System.Collections.Generic;
using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 연료 최대치, 이동 소비량, 엔진 레벨별 효율을 정의한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Icebreaker POC/Config/Fuel", fileName = "FuelConfig")]
    public sealed class FuelConfig : ScriptableObject
    {
        [Serializable]
        public sealed class EngineLevelStats
        {
            [SerializeField, Range(0.05f, 2f), Tooltip("기본 연료 소비량에 곱하는 엔진 효율 배율입니다. 낮을수록 효율이 좋습니다.")]
            private float _consumptionMultiplier = 1f;

            public float ConsumptionMultiplier => _consumptionMultiplier;
        }

        [SerializeField, Min(1f), Tooltip("한 런 시작 시 최대 연료량입니다.")]
        private float _maxFuel = 100f;

        [SerializeField, Min(0f), Tooltip("최대 추진 입력으로 이동할 때 초당 기본 연료 소비량입니다.")]
        private float _movementFuelPerSecond = 1f;

        [SerializeField, Tooltip("엔진 업그레이드 레벨 0부터 순서대로 적용할 효율입니다.")]
        private List<EngineLevelStats> _engineLevels = new();

        [SerializeField, Range(0f, 1f), Tooltip("일반 빙하 한 단위 파괴 시 연료 자원이 추가로 나올 확률입니다.")]
        private float _fuelDropChance = 0.035f;

        /// <summary>
        /// 현재 엔진 레벨에 맞는 연료 소비 배율을 반환한다.
        /// </summary>
        public float GetConsumptionMultiplier(int level)
        {
            if (_engineLevels == null || _engineLevels.Count == 0)
            {
                return 1f;
            }

            return _engineLevels[Mathf.Clamp(level, 0, _engineLevels.Count - 1)].ConsumptionMultiplier;
        }

        public float MaxFuel => _maxFuel;
        public float MovementFuelPerSecond => _movementFuelPerSecond;
        public float FuelDropChance => _fuelDropChance;
        public int MaxEngineLevel => Mathf.Max(0, (_engineLevels?.Count ?? 1) - 1);
    }
}
