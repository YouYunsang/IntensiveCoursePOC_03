using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 거대 자원과 전리품이 공유하는 필드 등장/해동/가치 데이터를 정의한다.
    /// </summary>
    public abstract class SpecialCargoDefinition : CargoItemDefinition
    {
        [Header("Field Discovery")]
        [SerializeField, Min(0f), Tooltip("이 특수 화물이 등장하기 시작하는 기지 기준 최소 거리입니다.")]
        private float _minimumSpawnDistance = 60f;

        [SerializeField, Min(0.01f), Tooltip("같은 거리대 특수 화물끼리의 상대 등장 가중치입니다.")]
        private float _spawnWeight = 1f;

        [SerializeField, Min(1), Tooltip("이 특수 화물을 감싼 얼음의 권장 강도 단계입니다.")]
        private int _iceTier = 2;

        [SerializeField, Min(0), Tooltip("판매 가능한 경우 품질 100% 기준 기본 판매 가격입니다.")]
        private int _baseSaleValue = 100;

        [SerializeField, Tooltip("해동/필드 POC 시각화에서 실제 내용물을 구분할 색상입니다.")]
        private Color _subjectColor = Color.white;

        public float MinimumSpawnDistance => _minimumSpawnDistance;
        public float SpawnWeight => _spawnWeight;
        public int IceTier => _iceTier;
        public int BaseSaleValue => _baseSaleValue;
        public Color SubjectColor => _subjectColor;
        public abstract SpecialCargoKind Kind { get; }
    }
}
