using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 거대 자원/전리품의 절차 생성과 필드 회수 연출에 필요한 공통 수치를 정의한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Icebreaker POC/Config/Special Discovery", fileName = "SpecialDiscoveryConfig")]
    public sealed class SpecialDiscoveryConfig : ScriptableObject
    {
        [SerializeField, Range(0f, 1f), Tooltip("한 청크에서 특수 발견물 생성을 시도할 확률입니다. 0.12는 12%이며, 생성되면 해당 청크에는 일반 자원 지대 대신 특수 발견물이 배치됩니다.")]
        private float _spawnChancePerChunk = 0.12f;

        [SerializeField, Min(0.5f), Tooltip("얼어붙은 특수 발견물 GameObject의 반지름입니다.")]
        private float _encasedRadius = 1.6f;

        [SerializeField, Min(0.1f), Tooltip("동일 빙하 단계 기본 내구도에 곱하는 특수 발견물 얼음 내구도 배수입니다.")]
        private float _iceDurabilityMultiplier = 1.35f;

        [SerializeField, Min(0.1f), Tooltip("얼음이 제거된 특수 화물이 자원선으로 이동하는 속도입니다.")]
        private float _pickupMoveSpeed = 7.5f;

        [SerializeField, Min(0.05f), Tooltip("자원선 중심에서 이 거리 이내에 도달하면 화물 적재를 시도합니다.")]
        private float _storeDistance = 0.35f;

        public float SpawnChancePerChunk => _spawnChancePerChunk;
        public float EncasedRadius => _encasedRadius;
        public float IceDurabilityMultiplier => _iceDurabilityMultiplier;
        public float PickupMoveSpeed => _pickupMoveSpeed;
        public float StoreDistance => _storeDistance;
    }
}
