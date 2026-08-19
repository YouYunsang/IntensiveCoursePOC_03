using System;
using System.Collections.Generic;
using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 쇄빙기 레벨별 성능과 등급 차이 보정 수치를 정의한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Icebreaker POC/Config/Breaker", fileName = "BreakerConfig")]
    public sealed class BreakerConfig : ScriptableObject
    {
        [Serializable]
        public sealed class LevelStats
        {
            [SerializeField, Min(1), Tooltip("이 레벨에서의 쇄빙 등급입니다.")]
            private int _breakerTier = 1;

            [SerializeField, Min(0.1f), Tooltip("빙하와 지속 접촉할 때의 초당 기본 쇄빙 피해입니다.")]
            private float _damagePerSecond = 20f;

            public int BreakerTier => _breakerTier;
            public float DamagePerSecond => _damagePerSecond;
        }

        [SerializeField, Tooltip("업그레이드 레벨 0부터 순서대로 적용할 성능입니다.")]
        private List<LevelStats> _levels = new();

        [Header("Tier Difference")]
        [SerializeField, Min(0f), Tooltip("쇄빙기 등급이 대상보다 높은 경우 피해 배율입니다.")]
        private float _overTierDamageMultiplier = 2.5f;

        [SerializeField, Min(0f), Tooltip("쇄빙기와 대상 등급이 같은 경우 피해 배율입니다.")]
        private float _sameTierDamageMultiplier = 1f;

        [SerializeField, Min(0f), Tooltip("쇄빙기가 대상보다 한 단계 낮을 때 피해 배율입니다.")]
        private float _underTierDamageMultiplier = 0.2f;

        [SerializeField, Min(1), Tooltip("이 값 이상 등급 차이가 나면 대상은 POC에서 파괴 불가로 처리합니다.")]
        private int _blockedTierGap = 2;

        [Header("Impact")]
        [SerializeField, Min(0f), Tooltip("파괴 불가 빙하에 부딪힐 때 쇄빙선에 가할 반발 충격량입니다.")]
        private float _blockedBounceImpulse = 5f;

        [SerializeField, Min(0f), Tooltip("파괴 불가 빙하 충돌 시 선체 기본 피해량입니다.")]
        private float _blockedHullDamage = 8f;

        [SerializeField, Min(0f), Tooltip("충돌 상대 속도 1당 추가되는 선체 피해량입니다.")]
        private float _speedHullDamageFactor = 0.7f;

        [SerializeField, Range(-1f, 1f), Tooltip("선수 방향 기준 이 Dot 값 이상 위치의 접촉만 쇄빙 판정합니다.")]
        private float _frontContactDotMinimum = 0.15f;

        /// <summary>
        /// 현재 업그레이드 레벨에 맞는 성능을 안전하게 반환한다.
        /// </summary>
        public LevelStats GetLevelStats(int level)
        {
            if (_levels == null || _levels.Count == 0)
            {
                return null;
            }

            return _levels[Mathf.Clamp(level, 0, _levels.Count - 1)];
        }

        /// <summary>
        /// 쇄빙기와 빙하의 등급 차이에 따른 실제 피해 배율을 계산한다.
        /// </summary>
        public float GetDamageMultiplier(int breakerTier, int targetTier)
        {
            int gap = targetTier - breakerTier;
            if (gap >= _blockedTierGap)
            {
                return 0f;
            }

            if (gap == 1)
            {
                return _underTierDamageMultiplier;
            }

            if (gap == 0)
            {
                return _sameTierDamageMultiplier;
            }

            return _overTierDamageMultiplier;
        }

        public int BlockedTierGap => _blockedTierGap;
        public float BlockedBounceImpulse => _blockedBounceImpulse;
        public float BlockedHullDamage => _blockedHullDamage;
        public float SpeedHullDamageFactor => _speedHullDamageFactor;
        public float FrontContactDotMinimum => _frontContactDotMinimum;
        public int MaxLevel => Mathf.Max(0, (_levels?.Count ?? 1) - 1);
    }
}
