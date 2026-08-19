using System.Collections.Generic;
using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 필드 생성, 화물 정산, 기지 해동, 전리품 전시가 동일 특수 화물 정의를 조회하도록 하는 카탈로그다.
    /// </summary>
    [CreateAssetMenu(menuName = "Icebreaker POC/Config/Special Cargo Catalog", fileName = "SpecialCargoCatalog")]
    public sealed class SpecialCargoCatalog : ScriptableObject
    {
        [SerializeField, Tooltip("POC에서 등장 가능한 거대 자원과 전리품 정의 목록입니다.")]
        private List<SpecialCargoDefinition> _definitions = new();

        public IReadOnlyList<SpecialCargoDefinition> Definitions => _definitions;

        /// <summary>
        /// 세이브에 저장된 ID로 특수 화물 정의를 찾는다.
        /// </summary>
        public SpecialCargoDefinition FindById(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            for (int i = 0; i < _definitions.Count; i++)
            {
                SpecialCargoDefinition definition = _definitions[i];
                if (definition != null && string.Equals(definition.Id, id, System.StringComparison.Ordinal))
                {
                    return definition;
                }
            }

            return null;
        }
    }
}
