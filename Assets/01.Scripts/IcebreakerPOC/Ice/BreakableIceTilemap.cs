using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// Tilemap 기반 다수 빙하 셀의 내부 HP와 파괴 상태를 하나의 컴포넌트에서 관리한다.
    /// </summary>
    [RequireComponent(typeof(Tilemap))]
    public sealed class BreakableIceTilemap : IceBreakableBehaviour
    {
        /// <summary>
        /// 절차 생성기가 런타임 셀을 초기화할 때 사용하는 입력 데이터다.
        /// </summary>
        public readonly struct CellSeed
        {
            /// <summary>한 Tilemap 셀의 초기 강도와 HP 값을 구성한다.</summary>
            public CellSeed(Vector3Int cell, IceTierDefinition tier, float health)
            {
                Cell = cell;
                Tier = tier;
                Health = health;
            }

            public Vector3Int Cell { get; }
            public IceTierDefinition Tier { get; }
            public float Health { get; }
        }

        private sealed class CellRuntimeState
        {
            /// <summary>한 Tilemap 셀의 런타임 강도와 HP 상태를 구성한다.</summary>
            public CellRuntimeState(IceTierDefinition tier, float health)
            {
                Tier = tier;
                Health = health;
            }

            public IceTierDefinition Tier { get; }
            public float Health { get; set; }
        }

        private const int NEIGHBOR_SEARCH_RADIUS = 1;

        [SerializeField, Tooltip("같은 GameObject의 Tilemap입니다. Reset에서 자동 연결됩니다.")]
        private Tilemap _tilemap;

        private readonly Dictionary<Vector3Int, CellRuntimeState> _cells = new();
        private Action<Vector3Int, float, bool> _cellStateChanged;

        /// <summary>
        /// Inspector에서 Tilemap 자기 참조를 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _tilemap = GetComponent<Tilemap>();
        }

        /// <summary>
        /// 런타임 안전을 위해 누락된 Tilemap 참조를 보완한다.
        /// </summary>
        private void Awake()
        {
            _tilemap ??= GetComponent<Tilemap>();
        }

        /// <summary>
        /// 청크 저장 상태에서 런타임 셀 HP를 복원한다.
        /// </summary>
        public void Initialize(IReadOnlyList<CellSeed> seeds, Action<Vector3Int, float, bool> cellStateChanged)
        {
            _cells.Clear();
            _cellStateChanged = cellStateChanged;

            if (seeds == null)
            {
                return;
            }

            for (int i = 0; i < seeds.Count; i++)
            {
                CellSeed seed = seeds[i];
                if (seed.Tier != null && seed.Health > 0f)
                {
                    _cells[seed.Cell] = new CellRuntimeState(seed.Tier, seed.Health);
                }
            }
        }

        /// <summary>
        /// 접촉점과 가장 가까운 실제 점유 셀의 강도 단계를 반환한다.
        /// </summary>
        public override int GetTargetTier(Vector2 worldPoint)
        {
            return TryResolveCell(worldPoint, out _, out CellRuntimeState state) && state?.Tier != null
                ? state.Tier.StrengthTier
                : int.MaxValue;
        }

        /// <summary>
        /// 해당 Tilemap 셀에 등급 차이 보정이 적용된 쇄빙 피해를 누적한다.
        /// </summary>
        public override BreakHitResult ApplyBreak(BreakHitContext context, BreakerConfig breakerConfig)
        {
            if (breakerConfig == null || !TryResolveCell(context.WorldPoint, out Vector3Int cell, out CellRuntimeState state) || state?.Tier == null)
            {
                return new BreakHitResult(false, false, false, 0, 0f);
            }

            int targetTier = state.Tier.StrengthTier;
            float multiplier = breakerConfig.GetDamageMultiplier(context.BreakerTier, targetTier);
            if (multiplier <= 0f)
            {
                return new BreakHitResult(true, true, false, targetTier, 0f);
            }

            float damage = Mathf.Max(0f, context.DamagePerSecond * multiplier * context.DeltaTime);
            state.Health = Mathf.Max(0f, state.Health - damage);
            bool destroyed = state.Health <= Mathf.Epsilon;
            _cellStateChanged?.Invoke(cell, state.Health, destroyed);

            if (destroyed)
            {
                Vector2 destroyedPosition = _tilemap.GetCellCenterWorld(cell);
                _cells.Remove(cell);
                _tilemap.SetTile(cell, null);
                GameplayEvents.RaiseIceDestroyed(destroyedPosition, targetTier);
            }

            return new BreakHitResult(true, false, destroyed, targetTier, damage);
        }

        /// <summary>
        /// Tilemap Collider 접점이 셀 경계에 걸리는 경우를 고려해 주변 점유 셀까지 검색한다.
        /// </summary>
        private bool TryResolveCell(Vector2 worldPoint, out Vector3Int resolvedCell, out CellRuntimeState state)
        {
            resolvedCell = _tilemap.WorldToCell(worldPoint);
            if (_cells.TryGetValue(resolvedCell, out state))
            {
                return true;
            }

            float bestSqrDistance = float.MaxValue;
            Vector3Int center = resolvedCell;
            for (int y = -NEIGHBOR_SEARCH_RADIUS; y <= NEIGHBOR_SEARCH_RADIUS; y++)
            {
                for (int x = -NEIGHBOR_SEARCH_RADIUS; x <= NEIGHBOR_SEARCH_RADIUS; x++)
                {
                    Vector3Int candidate = center + new Vector3Int(x, y, 0);
                    if (!_cells.TryGetValue(candidate, out CellRuntimeState candidateState))
                    {
                        continue;
                    }

                    float sqrDistance = ((Vector2)_tilemap.GetCellCenterWorld(candidate) - worldPoint).sqrMagnitude;
                    if (sqrDistance < bestSqrDistance)
                    {
                        bestSqrDistance = sqrDistance;
                        resolvedCell = candidate;
                        state = candidateState;
                    }
                }
            }

            return state != null;
        }
    }
}
