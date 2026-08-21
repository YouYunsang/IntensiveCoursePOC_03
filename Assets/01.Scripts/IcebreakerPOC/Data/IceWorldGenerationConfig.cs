using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 거대한 단일 절차 생성 빙하 지대를 청크 단위로 스트리밍하기 위한 설정이다.
    /// </summary>
    [CreateAssetMenu(menuName = "Icebreaker POC/Config/Ice World Generation", fileName = "IceWorldGenerationConfig")]
    public sealed class IceWorldGenerationConfig : ScriptableObject
    {
        [Serializable]
        public sealed class DistanceIceBand
        {
            [SerializeField, Min(0f), Tooltip("이 빙하 단계가 적용되기 시작하는 기지 기준 거리입니다.")]
            private float _minimumDistance;

            [SerializeField, Tooltip("해당 거리대에서 기본으로 사용할 빙하 단계입니다.")]
            private IceTierDefinition _iceTier;

            [SerializeField, Tooltip("Tilemap에 사용할 타일입니다.")]
            private TileBase _tile;

            public float MinimumDistance => _minimumDistance;
            public IceTierDefinition IceTier => _iceTier;
            public TileBase Tile => _tile;
        }

        [SerializeField, Min(4), Tooltip("한 청크의 한 변에 포함되는 타일 셀 수입니다.")]
        private int _chunkSize = 12;

        [SerializeField, Min(0.1f), Tooltip("한 빙하 타일 셀의 월드 크기입니다.")]
        private float _cellSize = 1f;

        [SerializeField, Range(1, 4), Tooltip("쇄빙선 주변에 동시에 로드할 청크 반경입니다.")]
        private int _activeChunkRadius = 2;

        [SerializeField, Min(1f), Tooltip("출항 지점 주변에서 처음부터 비워둘 원형 공간 반경입니다.")]
        private float _startClearRadius = 7f;

        [SerializeField, Range(0f, 1f), Tooltip("각 청크에 자원 빙하 지대가 하나 생성될 기본 확률입니다.")]
        private float _resourceDepositChancePerChunk = 0.28f;

        [SerializeField, Vector2IntRange(1, 12), Tooltip("자원 지대의 개별 자원 빙하 블럭 하나가 파괴될 때 방출할 자원 개수 범위입니다.")]
        private Vector2Int _resourceYieldRange = new(5, 10);

        [SerializeField, Min(0.5f), Tooltip("자원 지대를 구성하는 개별 자원 빙하 블럭 GameObject의 기본 반지름입니다.")]
        private float _largeDepositRadius = 1.25f;

        [SerializeField, Tooltip("거리 오름차순으로 빙하 난이도 구간을 정의합니다.")]
        private List<DistanceIceBand> _distanceBands = new();

        [SerializeField, Tooltip("POC에서 절차 생성할 6종 일반 자원입니다. 연료 자원은 별도로 관리합니다.")]
        private List<ResourceDefinition> _resources = new();

        /// <summary>
        /// 월드 거리 기준으로 사용할 빙하 단계 데이터를 찾는다.
        /// </summary>
        public DistanceIceBand GetBandForDistance(float distance)
        {
            DistanceIceBand selected = null;
            for (int i = 0; i < _distanceBands.Count; i++)
            {
                DistanceIceBand band = _distanceBands[i];
                if (band != null && distance >= band.MinimumDistance)
                {
                    selected = band;
                }
            }

            return selected;
        }

        /// <summary>
        /// 요청한 내부 강도 단계와 가장 가까운 빙하 구간을 찾는다.
        /// </summary>
        public DistanceIceBand GetBandForTier(int tier)
        {
            DistanceIceBand best = null;
            int bestDifference = int.MaxValue;
            for (int i = 0; i < _distanceBands.Count; i++)
            {
                DistanceIceBand band = _distanceBands[i];
                if (band?.IceTier == null)
                {
                    continue;
                }

                int difference = Mathf.Abs(band.IceTier.StrengthTier - tier);
                if (difference < bestDifference)
                {
                    best = band;
                    bestDifference = difference;
                }
            }

            return best;
        }

        public int ChunkSize => _chunkSize;
        public float CellSize => _cellSize;
        public int ActiveChunkRadius => _activeChunkRadius;
        public float StartClearRadius => _startClearRadius;
        public float ResourceDepositChancePerChunk => _resourceDepositChancePerChunk;
        public Vector2Int ResourceYieldRange => _resourceYieldRange;
        public float LargeDepositRadius => _largeDepositRadius;
        public IReadOnlyList<DistanceIceBand> DistanceBands => _distanceBands;
        public IReadOnlyList<ResourceDefinition> Resources => _resources;
    }

    /// <summary>
    /// Vector2Int 필드가 최소/최대 범위임을 Inspector에 설명하기 위한 경량 속성이다.
    /// </summary>
    public sealed class Vector2IntRangeAttribute : PropertyAttribute
    {
        /// <summary>Inspector 범위 설명용 최소/최대 값을 저장한다.</summary>
        public Vector2IntRangeAttribute(int minimum, int maximum)
        {
            Minimum = minimum;
            Maximum = maximum;
        }

        public int Minimum { get; }
        public int Maximum { get; }
    }
}
