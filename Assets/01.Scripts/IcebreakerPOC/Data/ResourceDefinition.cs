using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 일반 자원 빙하와 희귀 연료 픽업이 갖는 자원 전용 데이터를 정의한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Icebreaker POC/Data/Resource Definition", fileName = "ResourceDefinition")]
    public sealed class ResourceDefinition : CargoItemDefinition
    {
        [Header("Field")]
        [SerializeField, Min(0), Tooltip("이 자원이 등장하기 시작하는 기지 기준 최소 거리입니다.")]
        private float _minimumSpawnDistance;

        [SerializeField, Min(0.01f), Tooltip("절차 생성 시 동일 거리대 자원끼리의 상대 등장 가중치입니다.")]
        private float _spawnWeight = 1f;

        [SerializeField, Min(1), Tooltip("이 자원 빙하에 적용할 권장 빙하 강도 단계입니다.")]
        private int _iceTier = 1;

        [SerializeField, Tooltip("하나의 자원 지대를 구성할 자원 빙하 블럭 수의 최소/최대 범위입니다. 일반 자원만 사용합니다.")]
        private Vector2Int _depositClusterSizeRange = new(5, 9);

        [Header("Fuel")]
        [SerializeField, Tooltip("일반 화물이 아니라 즉시 연료로 흡수되는 특수 자원인지 여부입니다.")]
        private bool _isFuel;

        [SerializeField, Min(0f), Tooltip("연료 자원 1개가 회복시키는 연료량입니다.")]
        private float _fuelRestoreAmount = 10f;

        public float MinimumSpawnDistance => _minimumSpawnDistance;
        public float SpawnWeight => _spawnWeight;
        public int IceTier => _iceTier;
        public Vector2Int DepositClusterSizeRange => _depositClusterSizeRange;
        public bool IsFuel => _isFuel;
        public float FuelRestoreAmount => _fuelRestoreAmount;
    }
}
