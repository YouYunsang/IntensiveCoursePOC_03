using System;
using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 자원 빙하와 향후 거대 자원/전리품을 감싸는 대형 단일 빙하 오브젝트를 처리한다.
    /// </summary>
    public sealed class LargeIceChunk : IceBreakableBehaviour
    {
        [SerializeField, Tooltip("이 대형 빙하의 내부 강도/내구도 데이터입니다.")]
        private IceTierDefinition _tier;

        private float _health;
        private Action<float, bool> _stateChanged;

        public event Action Broken;

        /// <summary>
        /// 절차 생성 상태에서 빙하 단계와 남은 HP를 복원한다.
        /// </summary>
        public void Initialize(IceTierDefinition tier, float currentHealth, Action<float, bool> stateChanged)
        {
            _tier = tier;
            _health = currentHealth > 0f ? currentHealth : tier != null ? tier.Durability : 0f;
            _stateChanged = stateChanged;
        }

        /// <summary>
        /// 대형 빙하는 전체가 하나의 강도 단계를 가지므로 동일 값을 반환한다.
        /// </summary>
        public override int GetTargetTier(Vector2 worldPoint)
        {
            return _tier != null ? _tier.StrengthTier : int.MaxValue;
        }

        /// <summary>
        /// 대형 빙하 전체 HP에 등급 보정 쇄빙 피해를 적용한다.
        /// </summary>
        public override BreakHitResult ApplyBreak(BreakHitContext context, BreakerConfig breakerConfig)
        {
            if (_tier == null || breakerConfig == null || _health <= 0f)
            {
                return new BreakHitResult(false, false, false, 0, 0f);
            }

            int targetTier = _tier.StrengthTier;
            float multiplier = breakerConfig.GetDamageMultiplier(context.BreakerTier, targetTier);
            if (multiplier <= 0f)
            {
                return new BreakHitResult(true, true, false, targetTier, 0f);
            }

            float damage = Mathf.Max(0f, context.DamagePerSecond * multiplier * context.DeltaTime);
            _health = Mathf.Max(0f, _health - damage);
            bool destroyed = _health <= Mathf.Epsilon;
            _stateChanged?.Invoke(_health, destroyed);

            if (destroyed)
            {
                GameplayEvents.RaiseIceDestroyed(transform.position, targetTier);
                Broken?.Invoke();
                Destroy(gameObject);
            }

            return new BreakHitResult(true, false, destroyed, targetTier, damage);
        }
    }
}
