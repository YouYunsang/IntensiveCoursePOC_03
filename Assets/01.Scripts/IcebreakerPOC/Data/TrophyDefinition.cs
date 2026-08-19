using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 해동 후 전시대 또는 창고에 보관되는 전리품의 수익 데이터를 정의한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Icebreaker POC/Data/Trophy Definition", fileName = "TrophyDefinition")]
    public sealed class TrophyDefinition : SpecialCargoDefinition
    {
        [SerializeField, Min(0), Tooltip("품질 100% 전리품을 전시했을 때 한 런 종료마다 생성하는 골드입니다.")]
        private int _goldPerRun = 25;

        public override SpecialCargoKind Kind => SpecialCargoKind.Trophy;
        public int GoldPerRun => _goldPerRun;
    }
}
