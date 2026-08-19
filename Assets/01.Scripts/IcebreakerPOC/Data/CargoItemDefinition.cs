using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 일반 자원, 향후 거대 자원, 전리품이 동일 화물 시스템을 사용할 수 있도록 공통 정적 데이터를 정의한다.
    /// </summary>
    public abstract class CargoItemDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField, Tooltip("세이브 데이터에서 사용하는 고유 ID입니다. 출시 후에는 변경하지 않는 것을 권장합니다.")]
        private string _id = "cargo_item";

        [SerializeField, Tooltip("UI에 표시할 이름입니다.")]
        private string _displayName = "Cargo Item";

        [SerializeField, Tooltip("POC 필드/화물 표시에 사용할 색상입니다. 실제 아트 적용 시 Sprite 데이터로 확장할 수 있습니다.")]
        private Color _debugColor = Color.white;

        [Header("Cargo")]
        [SerializeField, Min(0.01f), Tooltip("화물 1개가 차지하는 무게입니다.")]
        private float _unitWeight = 1f;

        public string Id => _id;
        public string DisplayName => _displayName;
        public Color DebugColor => _debugColor;
        public float UnitWeight => _unitWeight;
    }
}
