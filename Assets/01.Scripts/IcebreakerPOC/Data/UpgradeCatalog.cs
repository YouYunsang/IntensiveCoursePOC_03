using System;
using System.Collections.Generic;
using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 업그레이드 단계별 비용을 데이터로 정의한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Icebreaker POC/Config/Upgrade Catalog", fileName = "UpgradeCatalog")]
    public sealed class UpgradeCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class ResourceCost
        {
            [SerializeField, Tooltip("비용으로 사용할 자원입니다.")]
            private ResourceDefinition _resource;

            [SerializeField, Min(1), Tooltip("필요 개수입니다.")]
            private int _amount = 1;

            public ResourceDefinition Resource => _resource;
            public int Amount => _amount;
        }

        [Serializable]
        public sealed class UpgradeLevelCost
        {
            [SerializeField, Tooltip("현재 레벨에서 다음 레벨로 올릴 때 필요한 자원 목록입니다.")]
            private List<ResourceCost> _costs = new();

            public IReadOnlyList<ResourceCost> Costs => _costs;
        }

        [Serializable]
        public sealed class UpgradeTrack
        {
            [SerializeField, Tooltip("이 트랙이 담당하는 업그레이드 항목입니다.")]
            private UpgradeType _type;

            [SerializeField, Tooltip("레벨 0→1 비용부터 순서대로 정의합니다.")]
            private List<UpgradeLevelCost> _levelCosts = new();

            public UpgradeType Type => _type;
            public IReadOnlyList<UpgradeLevelCost> LevelCosts => _levelCosts;
        }

        [SerializeField, Tooltip("POC 3종 업그레이드 비용 트랙입니다.")]
        private List<UpgradeTrack> _tracks = new();

        /// <summary>
        /// 지정 업그레이드의 현재 레벨에서 다음 레벨로 갈 때 필요한 비용을 찾는다.
        /// </summary>
        public UpgradeLevelCost GetNextCost(UpgradeType type, int currentLevel)
        {
            for (int i = 0; i < _tracks.Count; i++)
            {
                UpgradeTrack track = _tracks[i];
                if (track == null || track.Type != type)
                {
                    continue;
                }

                if (currentLevel < 0 || currentLevel >= track.LevelCosts.Count)
                {
                    return null;
                }

                return track.LevelCosts[currentLevel];
            }

            return null;
        }

        /// <summary>
        /// 업그레이드 트랙에 정의된 최대 구매 레벨을 반환한다.
        /// </summary>
        public int GetMaxLevel(UpgradeType type)
        {
            for (int i = 0; i < _tracks.Count; i++)
            {
                UpgradeTrack track = _tracks[i];
                if (track != null && track.Type == type)
                {
                    return track.LevelCosts.Count;
                }
            }

            return 0;
        }
    }
}
