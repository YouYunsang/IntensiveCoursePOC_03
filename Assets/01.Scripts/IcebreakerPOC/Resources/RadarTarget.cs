using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 레이더 센서가 감지할 수 있는 필드 대상의 표시 의미만 제공한다.
    /// </summary>
    public sealed class RadarTarget : MonoBehaviour
    {
        [SerializeField, Tooltip("레이더에서 구분할 대상 종류입니다.")]
        private RadarTargetCategory _category = RadarTargetCategory.Resource;

        [SerializeField, Tooltip("정확한 위치 또는 방향만 표시할지 결정합니다.")]
        private RadarTargetPrecision _precision = RadarTargetPrecision.ApproximateDirection;

        public RadarTargetCategory Category => _category;
        public RadarTargetPrecision Precision => _precision;

        /// <summary>
        /// 절차 생성 시 레이더 표시 속성을 설정한다.
        /// </summary>
        public void Initialize(RadarTargetCategory category, RadarTargetPrecision precision)
        {
            _category = category;
            _precision = precision;
        }
    }
}
