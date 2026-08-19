using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 쇄빙선 중심 근거리 레이더의 탐지/표시 수치를 정의한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Icebreaker POC/Config/Radar", fileName = "RadarConfig")]
    public sealed class RadarConfig : ScriptableObject
    {
        [SerializeField, Min(1f), Tooltip("쇄빙선 중심 실제 탐지 반경입니다.")]
        private float _scanRadius = 18f;

        [SerializeField, Min(0.02f), Tooltip("레이더 재탐색 주기입니다.")]
        private float _scanInterval = 0.15f;

        [SerializeField, Min(1), Tooltip("한 번의 스캔에서 처리할 최대 대상 수입니다. 런타임 할당을 줄이기 위해 고정 버퍼를 사용합니다.")]
        private int _maxTargets = 64;

        [SerializeField, Range(0f, 1f), Tooltip("일반 자원의 방향만 보여줄 때 레이더 원 안에서 표시할 고정 반지름 비율입니다.")]
        private float _approximateDirectionRadius = 0.82f;

        public float ScanRadius => _scanRadius;
        public float ScanInterval => _scanInterval;
        public int MaxTargets => _maxTargets;
        public float ApproximateDirectionRadius => _approximateDirectionRadius;
    }
}
