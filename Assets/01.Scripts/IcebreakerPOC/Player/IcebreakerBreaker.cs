using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 선수 충돌을 쇄빙 판정으로 변환하고 고등급 빙하의 반발/선체 피해를 처리한다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class IcebreakerBreaker : MonoBehaviour
    {
        private const float IMPACT_FEEDBACK_INTERVAL = 0.1f;
        [SerializeField, Tooltip("쇄빙기 레벨과 등급 차이 보정 데이터입니다.")]
        private BreakerConfig _config;

        [SerializeField, Tooltip("같은 GameObject의 Rigidbody2D입니다. Reset에서 자동 연결됩니다.")]
        private Rigidbody2D _rigidbody;

        [SerializeField, Tooltip("같은 GameObject의 선체 내구도 컴포넌트입니다. Reset에서 자동 연결됩니다.")]
        private IcebreakerHull _hull;

        private RunState _runState = RunState.AtBase;
        private float _nextImpactFeedbackTime;

        /// <summary>
        /// Inspector에서 같은 GameObject의 필수 참조를 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _rigidbody = GetComponent<Rigidbody2D>();
            _hull = GetComponent<IcebreakerHull>();
        }

        /// <summary>
        /// 런타임 안전을 위해 누락된 자기 컴포넌트 참조를 보완한다.
        /// </summary>
        private void Awake()
        {
            _rigidbody ??= GetComponent<Rigidbody2D>();
            _hull ??= GetComponent<IcebreakerHull>();
        }

        /// <summary>
        /// 런 상태 변경을 구독한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.RunStateChanged += HandleRunStateChanged;
        }

        /// <summary>
        /// 비활성화 시 런 상태 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.RunStateChanged -= HandleRunStateChanged;
        }

        /// <summary>
        /// 빙하와 지속 접촉하는 동안 선수 위치와 업그레이드 성능을 기준으로 쇄빙 피해를 준다.
        /// </summary>
        private void OnCollisionStay2D(Collision2D collision)
        {
            if (_runState != RunState.Exploring || _config == null || collision.contactCount <= 0)
            {
                return;
            }

            IceBreakableBehaviour target = collision.collider.GetComponent<IceBreakableBehaviour>();
            if (target == null)
            {
                return;
            }

            ContactPoint2D contact = collision.GetContact(0);
            if (!IsFrontContact(contact.point))
            {
                return;
            }

            int breakerLevel = ProgressionRuntime.GetUpgradeLevel(UpgradeType.Breaker);
            BreakerConfig.LevelStats stats = _config.GetLevelStats(breakerLevel);
            if (stats == null)
            {
                return;
            }

            BreakHitContext context = new(contact.point, stats.BreakerTier, stats.DamagePerSecond, Time.fixedDeltaTime);
            BreakHitResult result = target.ApplyBreak(context, _config);
            if (!result.ValidTarget)
            {
                return;
            }

            if (result.Destroyed || Time.time >= _nextImpactFeedbackTime)
            {
                _nextImpactFeedbackTime = Time.time + IMPACT_FEEDBACK_INTERVAL;
                float feedback = result.Blocked ? 1f : Mathf.Clamp01(result.DamageApplied / Mathf.Max(stats.DamagePerSecond * Time.fixedDeltaTime, Mathf.Epsilon));
                GameplayEvents.RaiseIceImpactFeedback(feedback);
                GameplayEvents.RaiseIceBreakParticleRequested(new IceBreakParticleRequest(contact.point, contact.normal, feedback));
            }
        }

        /// <summary>
        /// 파괴 불가 빙하에 처음 부딪힐 때 반발과 선체 피해를 한 번 적용한다.
        /// </summary>
        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (_runState != RunState.Exploring || _config == null || _rigidbody == null || collision.contactCount <= 0)
            {
                return;
            }

            IceBreakableBehaviour target = collision.collider.GetComponent<IceBreakableBehaviour>();
            if (target == null)
            {
                return;
            }

            ContactPoint2D contact = collision.GetContact(0);
            if (!IsFrontContact(contact.point))
            {
                return;
            }

            int breakerLevel = ProgressionRuntime.GetUpgradeLevel(UpgradeType.Breaker);
            BreakerConfig.LevelStats stats = _config.GetLevelStats(breakerLevel);
            if (stats == null)
            {
                return;
            }

            int tierGap = target.GetTargetTier(contact.point) - stats.BreakerTier;
            if (tierGap < _config.BlockedTierGap)
            {
                return;
            }

            _rigidbody.AddForce(contact.normal * _config.BlockedBounceImpulse, ForceMode2D.Impulse);
            float impactSpeed = collision.relativeVelocity.magnitude;
            float hullDamage = _config.BlockedHullDamage + impactSpeed * _config.SpeedHullDamageFactor;
            _hull?.ApplyDamage(hullDamage);
            GameplayEvents.RaiseIceImpactFeedback(1f);
            GameplayEvents.RaiseIceBreakParticleRequested(new IceBreakParticleRequest(contact.point, contact.normal, 1f));
        }

        /// <summary>
        /// 접촉점이 쇄빙선 선수 방향에 있는지 Dot 값으로 판단한다.
        /// </summary>
        private bool IsFrontContact(Vector2 worldPoint)
        {
            Vector2 direction = (worldPoint - (Vector2)transform.position).normalized;
            return Vector2.Dot(transform.up, direction) >= _config.FrontContactDotMinimum;
        }

        /// <summary>
        /// 탐험 상태에서만 쇄빙 판정을 허용하도록 현재 상태를 저장한다.
        /// </summary>
        private void HandleRunStateChanged(RunState state)
        {
            _runState = state;
        }
    }
}
