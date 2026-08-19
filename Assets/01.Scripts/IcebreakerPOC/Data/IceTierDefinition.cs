using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 빙하 한 단계의 내부 강도와 내구도를 정의한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Icebreaker POC/Data/Ice Tier Definition", fileName = "IceTier")]
    public sealed class IceTierDefinition : ScriptableObject
    {
        [SerializeField, Min(1), Tooltip("쇄빙기 등급과 비교되는 내부 강도 단계입니다. 플레이어 UI에는 직접 노출하지 않습니다.")]
        private int _strengthTier = 1;

        [SerializeField, Min(1f), Tooltip("해당 빙하 한 단위의 내부 내구도입니다. 플레이어 UI에는 직접 노출하지 않습니다.")]
        private float _durability = 20f;

        [SerializeField, Tooltip("POC에서 빙하 등급을 구분하기 위한 색상입니다.")]
        private Color _debugColor = Color.cyan;

        public int StrengthTier => _strengthTier;
        public float Durability => _durability;
        public Color DebugColor => _debugColor;
    }
}
