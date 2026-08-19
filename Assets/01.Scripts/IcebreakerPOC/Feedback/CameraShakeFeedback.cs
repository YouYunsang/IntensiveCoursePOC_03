using UnityEngine;
#if ICEBREAKER_DOTWEEN
using DG.Tweening;
#endif

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 빙하를 박살 내는 핵심 손맛을 위해 충돌 강도에 비례한 카메라 진동을 담당한다.
    /// </summary>
    public sealed class CameraShakeFeedback : MonoBehaviour
    {
        [SerializeField, Tooltip("쇄빙 카메라 진동 수치입니다.")]
        private FeedbackConfig _config;

        private float _remainingTime;
        private float _currentStrength;
        private Vector3 _baseLocalPosition;

        /// <summary>
        /// 시작 로컬 위치를 보존한다.
        /// </summary>
        private void Awake()
        {
            _baseLocalPosition = transform.localPosition;
        }

        /// <summary>
        /// 쇄빙 충돌 피드백 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.IceImpactFeedback += HandleIceImpactFeedback;
        }

        /// <summary>
        /// 비활성화 시 이벤트와 진행 중인 Tween/진동 상태를 정리한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.IceImpactFeedback -= HandleIceImpactFeedback;
#if ICEBREAKER_DOTWEEN
            transform.DOKill();
#endif
            _remainingTime = 0f;
            transform.localPosition = _baseLocalPosition;
        }

        /// <summary>
        /// 충돌 강도를 카메라 진동으로 변환하고 DOTween이 있으면 DOShakePosition을 사용한다.
        /// </summary>
        private void HandleIceImpactFeedback(float intensity)
        {
            if (_config == null || intensity <= 0f)
            {
                return;
            }

            float strength = _config.ShakeStrength * Mathf.Clamp01(intensity);
#if ICEBREAKER_DOTWEEN
            transform.DOKill();
            transform.localPosition = _baseLocalPosition;
            transform.DOShakePosition(
                _config.ShakeDuration,
                strength,
                _config.ShakeVibrato,
                _config.ShakeRandomness,
                false,
                true).SetUpdate(true);
#else
            _remainingTime = Mathf.Max(_remainingTime, _config.ShakeDuration);
            _currentStrength = Mathf.Max(_currentStrength, strength);
#endif
        }

#if !ICEBREAKER_DOTWEEN
        /// <summary>
        /// DOTween이 설치되지 않은 프로젝트에서도 POC가 동작하도록 간단한 할당 없는 진동 폴백을 제공한다.
        /// </summary>
        private void LateUpdate()
        {
            if (_remainingTime <= 0f || _config == null)
            {
                transform.localPosition = _baseLocalPosition;
                return;
            }

            _remainingTime -= Time.unscaledDeltaTime;
            float normalized = Mathf.Clamp01(_remainingTime / _config.ShakeDuration);
            float phase = Time.unscaledTime * _config.FallbackShakeFrequency;
            Vector2 offset = new(Mathf.Sin(phase * 1.17f), Mathf.Cos(phase * 0.93f));
            transform.localPosition = _baseLocalPosition + (Vector3)(offset * _currentStrength * normalized);

            if (_remainingTime <= 0f)
            {
                _currentStrength = 0f;
                transform.localPosition = _baseLocalPosition;
            }
        }
#endif
    }
}
