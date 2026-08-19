using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 카메라 추종과 쇄빙 타격 진동의 연출 수치를 정의한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Icebreaker POC/Config/Feedback", fileName = "FeedbackConfig")]
    public sealed class FeedbackConfig : ScriptableObject
    {
        [Header("Camera Follow")]
        [SerializeField, Min(0.01f), Tooltip("카메라가 쇄빙선 위치를 따라가는 SmoothDamp 시간입니다.")]
        private float _followSmoothTime = 0.16f;

        [Header("Ice Impact Shake")]
        [SerializeField, Min(0.01f), Tooltip("한 번의 쇄빙 충돌 진동 지속 시간입니다.")]
        private float _shakeDuration = 0.12f;

        [SerializeField, Min(0f), Tooltip("최대 강도 쇄빙 충돌 시 카메라 위치 진동 크기입니다.")]
        private float _shakeStrength = 0.12f;

        [SerializeField, Range(1, 30), Tooltip("DOTween 사용 시 DOShakePosition의 진동 횟수입니다.")]
        private int _shakeVibrato = 10;

        [SerializeField, Range(0f, 180f), Tooltip("DOTween 사용 시 진동 무작위 각도입니다.")]
        private float _shakeRandomness = 90f;

        [SerializeField, Min(0.1f), Tooltip("DOTween이 없을 때 기본 카메라 진동 주파수입니다.")]
        private float _fallbackShakeFrequency = 38f;

        public float FollowSmoothTime => _followSmoothTime;
        public float ShakeDuration => _shakeDuration;
        public float ShakeStrength => _shakeStrength;
        public int ShakeVibrato => _shakeVibrato;
        public float ShakeRandomness => _shakeRandomness;
        public float FallbackShakeFrequency => _fallbackShakeFrequency;
    }
}
