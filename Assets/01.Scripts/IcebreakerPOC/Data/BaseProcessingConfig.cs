using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 기지 화염방사기 해동과 드릴 분해 POC의 작업 감각/손실 규칙을 데이터로 정의한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Icebreaker POC/Config/Base Processing", fileName = "BaseProcessingConfig")]
    public sealed class BaseProcessingConfig : ScriptableObject
    {
        [Header("Grid")]
        [SerializeField, Range(6, 24), Tooltip("해동/드릴 작업 영역을 가로로 나눌 셀 수입니다.")]
        private int _columns = 14;

        [SerializeField, Range(4, 20), Tooltip("해동/드릴 작업 영역을 세로로 나눌 셀 수입니다.")]
        private int _rows = 10;

        [Header("Thaw")]
        [SerializeField, Min(0.02f), Tooltip("화염 중심이 한 셀을 완전히 녹이는 데 필요한 누적 시간입니다.")]
        private float _thawSecondsPerCell = 0.18f;

        [SerializeField, Range(0.5f, 4f), Tooltip("화염 브러시의 셀 단위 반지름입니다.")]
        private float _flameBrushRadiusCells = 1.45f;

        [SerializeField, Min(0.01f), Tooltip("이미 해동된 부분을 계속 가열했을 때 초당 누적되는 손상량입니다.")]
        private float _overheatDamagePerSecond = 0.45f;

        [Header("Drill")]
        [SerializeField, Min(0.02f), Tooltip("드릴 중심이 한 셀을 완전히 분해하는 데 필요한 누적 시간입니다.")]
        private float _drillSecondsPerCell = 0.13f;

        [SerializeField, Range(0.3f, 2f), Tooltip("드릴 브러시의 셀 단위 반지름입니다.")]
        private float _drillBrushRadiusCells = 0.8f;

        public int Columns => _columns;
        public int Rows => _rows;
        public int CellCount => _columns * _rows;
        public float ThawSecondsPerCell => _thawSecondsPerCell;
        public float FlameBrushRadiusCells => _flameBrushRadiusCells;
        public float OverheatDamagePerSecond => _overheatDamagePerSecond;
        public float DrillSecondsPerCell => _drillSecondsPerCell;
        public float DrillBrushRadiusCells => _drillBrushRadiusCells;
    }
}
