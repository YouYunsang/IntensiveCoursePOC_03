using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// Tilemap 셀과 대형 빙하 GameObject를 동일 쇄빙기로 다루기 위한 다형성 경계다.
    /// </summary>
    public abstract class IceBreakableBehaviour : MonoBehaviour
    {
        /// <summary>
        /// 지정 월드 위치에 있는 빙하의 내부 강도 단계를 반환한다.
        /// </summary>
        public abstract int GetTargetTier(Vector2 worldPoint);

        /// <summary>
        /// 지정 월드 위치에 쇄빙 피해를 적용하고 결과를 반환한다.
        /// </summary>
        public abstract BreakHitResult ApplyBreak(BreakHitContext context, BreakerConfig breakerConfig);
    }
}
