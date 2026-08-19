using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// POC 런 시작/귀환/내구도와 관련된 공통 수치를 정의한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Icebreaker POC/Config/Run", fileName = "RunConfig")]
    public sealed class RunConfig : ScriptableObject
    {
        [SerializeField, Min(1f), Tooltip("한 런 시작 시 쇄빙선 최대 선체 내구도입니다.")]
        private float _maxHull = 100f;

        [SerializeField, Min(0f), Tooltip("출항 직후 귀환 지점에 다시 닿아 즉시 런이 끝나는 것을 막기 위한 최소 이동 거리입니다.")]
        private float _minimumTravelDistanceBeforeReturn = 12f;

        [SerializeField, Min(0.1f), Tooltip("기본 귀환 지점의 트리거 반경입니다.")]
        private float _returnZoneRadius = 2.5f;

        [SerializeField, Tooltip("첫 런의 고정 시드입니다. 0이면 시간 기반 시드를 사용합니다.")]
        private int _seed;

        public float MaxHull => _maxHull;
        public float MinimumTravelDistanceBeforeReturn => _minimumTravelDistanceBeforeReturn;
        public float ReturnZoneRadius => _returnZoneRadius;
        public int Seed => _seed;
    }
}
