using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 기지에서 해동 후 드릴 분해를 거쳐 일반 자원으로 환원되는 거대 자원을 정의한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Icebreaker POC/Data/Giant Resource Definition", fileName = "GiantResourceDefinition")]
    public sealed class GiantResourceDefinition : SpecialCargoDefinition
    {
        [SerializeField, Tooltip("드릴 분해 완료 시 실제로 획득할 일반 자원 종류입니다.")]
        private ResourceDefinition _outputResource;

        [SerializeField, Min(1), Tooltip("해동 손상이 전혀 없을 때 드릴 분해로 얻는 기본 자원 수량입니다.")]
        private int _baseYieldAmount = 20;

        public override SpecialCargoKind Kind => SpecialCargoKind.GiantResource;
        public ResourceDefinition OutputResource => _outputResource;
        public int BaseYieldAmount => _baseYieldAmount;
    }
}
