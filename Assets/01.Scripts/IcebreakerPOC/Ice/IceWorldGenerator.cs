using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 하나의 거대한 절차 생성 빙하 지대를 청크 단위로 스트리밍하고 파괴 상태를 런 동안 보존한다.
    /// </summary>
    [RequireComponent(typeof(Grid))]
    public sealed class IceWorldGenerator : MonoBehaviour
    {
        private const int HASH_MULTIPLIER = 397;
        private const int RESOURCE_CLUSTER_LAYOUT_ATTEMPTS = 16;
        private const float RESOURCE_CLUSTER_SPACING_MULTIPLIER = 1.72f;

        private static readonly Vector2Int[] CARDINAL_DIRECTIONS =
        {
            Vector2Int.up,
            Vector2Int.right,
            Vector2Int.down,
            Vector2Int.left
        };

        private sealed class CellData
        {
            public Vector3Int Cell { get; set; }
            public IceTierDefinition Tier { get; set; }
            public TileBase Tile { get; set; }
            public float Health { get; set; }
            public bool Destroyed { get; set; }
        }

        private sealed class DepositBlockData
        {
            public Vector2 WorldPosition { get; set; }
            public int YieldAmount { get; set; }
            public float Health { get; set; }
            public bool Destroyed { get; set; }
        }

        private sealed class DepositClusterData
        {
            public Vector2 WorldCenter { get; set; }
            public ResourceDefinition Resource { get; set; }
            public IceTierDefinition Tier { get; set; }
            public List<DepositBlockData> Blocks { get; } = new();
        }

        private sealed class SpecialDepositData
        {
            public Vector2 WorldPosition { get; set; }
            public SpecialCargoDefinition Definition { get; set; }
            public IceTierDefinition Tier { get; set; }
            public float Health { get; set; }
            public bool Destroyed { get; set; }
        }

        private sealed class ChunkData
        {
            public Vector2Int Coordinate { get; set; }
            public List<CellData> Cells { get; } = new();
            public Dictionary<Vector3Int, CellData> CellLookup { get; } = new();
            public List<DepositClusterData> DepositClusters { get; } = new();
            public List<SpecialDepositData> SpecialDeposits { get; } = new();
            public GameObject RuntimeRoot { get; set; }
        }

        [SerializeField, Tooltip("청크 크기, 거리별 빙하 단계, 자원 생성 규칙 데이터입니다.")]
        private IceWorldGenerationConfig _config;

        [SerializeField, Tooltip("POC 대형 자원 빙하에 공통으로 사용할 Sprite입니다.")]
        private Sprite _largeIceSprite;

        [SerializeField, Tooltip("얼음이 제거된 특수 화물에 사용할 POC Sprite입니다.")]
        private Sprite _specialPickupSprite;

        [SerializeField, Tooltip("거대 자원/전리품 정적 데이터 목록입니다.")]
        private SpecialCargoCatalog _specialCargoCatalog;

        [SerializeField, Tooltip("거대 자원/전리품 절차 생성 및 회수 설정입니다.")]
        private SpecialDiscoveryConfig _specialDiscoveryConfig;

        [SerializeField, Tooltip("같은 GameObject의 Grid입니다. Reset에서 자동 연결됩니다.")]
        private Grid _grid;

        private readonly Dictionary<Vector2Int, ChunkData> _chunks = new();
        private readonly List<Vector2Int> _unloadBuffer = new();
        private readonly Dictionary<IceTierDefinition, Tile> _runtimeTileFallbacks = new();
        private RunStartContext _runContext;
        private RunState _runState = RunState.AtBase;
        private Vector2Int _lastCenterChunk = new(int.MinValue, int.MinValue);
        private int _nextRuntimeClusterId = 1;

        /// <summary>
        /// Inspector에서 Grid 자기 참조를 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _grid = GetComponent<Grid>();
        }

        /// <summary>
        /// 런타임 안전을 위해 누락된 Grid 참조만 보완한다.
        /// </summary>
        private void Awake()
        {
            _grid ??= GetComponent<Grid>();
            EnsureVisualFallbacks();
        }

        /// <summary>
        /// 런 시작/종료와 쇄빙선 위치 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.RunStarted += HandleRunStarted;
            GameplayEvents.RunCompleted += HandleRunEnded;
            GameplayEvents.RunFailed += HandleRunEnded;
            GameplayEvents.RunStateChanged += HandleRunStateChanged;
            GameplayEvents.ShipPoseChanged += HandleShipPoseChanged;
        }

        /// <summary>
        /// 비활성화 시 모든 월드 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.RunStarted -= HandleRunStarted;
            GameplayEvents.RunCompleted -= HandleRunEnded;
            GameplayEvents.RunFailed -= HandleRunEnded;
            GameplayEvents.RunStateChanged -= HandleRunStateChanged;
            GameplayEvents.ShipPoseChanged -= HandleShipPoseChanged;
        }

        /// <summary>
        /// 런타임에 생성한 임시 Tile ScriptableObject를 정리한다.
        /// </summary>
        private void OnDestroy()
        {
            foreach (KeyValuePair<IceTierDefinition, Tile> pair in _runtimeTileFallbacks)
            {
                if (pair.Value != null)
                {
                    Destroy(pair.Value);
                }
            }

            _runtimeTileFallbacks.Clear();
        }

        /// <summary>
        /// 새 런 시작 시 이전 청크 상태를 비우고 출항 지점 주변 청크를 생성한다.
        /// </summary>
        private void HandleRunStarted(RunStartContext context)
        {
            ClearAllChunks();
            EnsureVisualFallbacks();
            _runContext = context;
            _lastCenterChunk = new Vector2Int(int.MinValue, int.MinValue);
            _nextRuntimeClusterId = 1;

            if (_grid != null && _config != null)
            {
                _grid.cellSize = new Vector3(_config.CellSize, _config.CellSize, 1f);
                UpdateActiveChunks(context.SpawnPosition);
            }
        }

        /// <summary>
        /// 런이 끝나면 필드 오브젝트와 런 전용 절차 생성 상태를 모두 정리한다.
        /// </summary>
        private void HandleRunEnded()
        {
            ClearAllChunks();
        }

        /// <summary>
        /// 현재 런 상태를 저장한다.
        /// </summary>
        private void HandleRunStateChanged(RunState state)
        {
            _runState = state;
        }

        /// <summary>
        /// 쇄빙선이 다른 청크로 이동했을 때만 주변 청크 로드/언로드를 갱신한다.
        /// </summary>
        private void HandleShipPoseChanged(Vector2 position, Vector2 forward)
        {
            if ((_runState != RunState.Exploring && _runState != RunState.Returning) || _config == null)
            {
                return;
            }

            Vector2Int center = WorldToChunk(position);
            if (center == _lastCenterChunk)
            {
                return;
            }

            UpdateActiveChunks(position);
        }

        /// <summary>
        /// 현재 쇄빙선 청크 주변의 필요한 청크를 로드하고 멀어진 런타임 오브젝트만 언로드한다.
        /// </summary>
        private void UpdateActiveChunks(Vector2 shipPosition)
        {
            Vector2Int center = WorldToChunk(shipPosition);
            _lastCenterChunk = center;
            int radius = _config.ActiveChunkRadius;

            for (int y = -radius; y <= radius; y++)
            {
                for (int x = -radius; x <= radius; x++)
                {
                    Vector2Int coordinate = center + new Vector2Int(x, y);
                    if (!_chunks.TryGetValue(coordinate, out ChunkData chunk))
                    {
                        chunk = GenerateChunkData(coordinate);
                        _chunks.Add(coordinate, chunk);
                    }

                    if (chunk.RuntimeRoot == null)
                    {
                        InstantiateChunk(chunk);
                    }
                }
            }

            _unloadBuffer.Clear();
            foreach (KeyValuePair<Vector2Int, ChunkData> pair in _chunks)
            {
                if (pair.Value.RuntimeRoot == null)
                {
                    continue;
                }

                Vector2Int delta = pair.Key - center;
                if (Mathf.Abs(delta.x) > radius || Mathf.Abs(delta.y) > radius)
                {
                    _unloadBuffer.Add(pair.Key);
                }
            }

            for (int i = 0; i < _unloadBuffer.Count; i++)
            {
                ChunkData chunk = _chunks[_unloadBuffer[i]];
                Destroy(chunk.RuntimeRoot);
                chunk.RuntimeRoot = null;
            }
        }

        /// <summary>
        /// 동일 런 시드와 청크 좌표에서 항상 같은 기본 빙하/자원 지대 배치를 생성한다.
        /// </summary>
        private ChunkData GenerateChunkData(Vector2Int coordinate)
        {
            ChunkData chunk = new() { Coordinate = coordinate };
            int chunkSeed = CombineSeed(_runContext.Seed, coordinate.x, coordinate.y);
            System.Random random = new(chunkSeed);
            SpecialDepositData specialDeposit = TryGenerateSpecialDeposit(coordinate, random);
            if (specialDeposit != null)
            {
                chunk.SpecialDeposits.Add(specialDeposit);
            }

            DepositClusterData depositCluster = specialDeposit == null ? TryGenerateDepositCluster(coordinate, random) : null;
            if (depositCluster != null)
            {
                chunk.DepositClusters.Add(depositCluster);
            }

            int chunkSize = _config.ChunkSize;
            Vector3Int baseCell = new(coordinate.x * chunkSize, coordinate.y * chunkSize, 0);
            for (int localY = 0; localY < chunkSize; localY++)
            {
                for (int localX = 0; localX < chunkSize; localX++)
                {
                    Vector3Int cell = baseCell + new Vector3Int(localX, localY, 0);
                    Vector2 worldCenter = CellToWorldCenter(cell);
                    if (Vector2.Distance(worldCenter, _runContext.SpawnPosition) < _config.StartClearRadius)
                    {
                        continue;
                    }

                    if (depositCluster != null && IsCellReservedByDepositCluster(worldCenter, depositCluster))
                    {
                        continue;
                    }

                    if (specialDeposit != null && _specialDiscoveryConfig != null &&
                        Vector2.Distance(worldCenter, specialDeposit.WorldPosition) <= _specialDiscoveryConfig.EncasedRadius * 1.15f)
                    {
                        continue;
                    }

                    IceWorldGenerationConfig.DistanceIceBand band = _config.GetBandForDistance(Vector2.Distance(worldCenter, _runContext.SpawnPosition));
                    if (band?.IceTier == null)
                    {
                        continue;
                    }

                    TileBase renderTile = ResolveRenderableTile(band);
                    if (renderTile == null)
                    {
                        continue;
                    }

                    CellData cellData = new()
                    {
                        Cell = cell,
                        Tier = band.IceTier,
                        Tile = renderTile,
                        Health = band.IceTier.Durability,
                        Destroyed = false
                    };
                    chunk.Cells.Add(cellData);
                    chunk.CellLookup[cell] = cellData;
                }
            }

            return chunk;
        }

        /// <summary>
        /// 일반 빙하 셀이 자원 지대 블럭과 겹치는지 검사해 자원 블럭 주변에 필요한 최소 공간만 비운다.
        /// </summary>
        private bool IsCellReservedByDepositCluster(Vector2 worldCenter, DepositClusterData cluster)
        {
            float clearRadius = _config.LargeDepositRadius + _config.CellSize * 0.55f;
            for (int i = 0; i < cluster.Blocks.Count; i++)
            {
                if (Vector2.Distance(worldCenter, cluster.Blocks[i].WorldPosition) <= clearRadius)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 청크 거리와 특수 화물 가중치를 기준으로 일반 자원보다 희귀한 거대 자원/전리품을 최대 하나 생성한다.
        /// </summary>
        private SpecialDepositData TryGenerateSpecialDeposit(Vector2Int coordinate, System.Random random)
        {
            if (_specialCargoCatalog == null || _specialDiscoveryConfig == null || _specialCargoCatalog.Definitions == null ||
                _specialCargoCatalog.Definitions.Count == 0 || random.NextDouble() > _specialDiscoveryConfig.SpawnChancePerChunk)
            {
                return null;
            }

            int chunkSize = _config.ChunkSize;
            float chunkWorldSize = chunkSize * _config.CellSize;
            Vector2 chunkMin = new(coordinate.x * chunkWorldSize, coordinate.y * chunkWorldSize);
            Vector2 chunkCenter = chunkMin + Vector2.one * (chunkWorldSize * 0.5f);
            float centerDistance = Vector2.Distance(chunkCenter, _runContext.SpawnPosition);
            if (centerDistance < _config.StartClearRadius + _specialDiscoveryConfig.EncasedRadius)
            {
                return null;
            }

            SpecialCargoDefinition definition = PickWeightedSpecialCargo(centerDistance, random);
            if (definition == null)
            {
                return null;
            }

            IceWorldGenerationConfig.DistanceIceBand tierBand = _config.GetBandForTier(definition.IceTier);
            if (tierBand?.IceTier == null)
            {
                return null;
            }

            float margin = _specialDiscoveryConfig.EncasedRadius + _config.CellSize;
            if (chunkWorldSize <= margin * 2f)
            {
                return null;
            }

            float x = Mathf.Lerp(chunkMin.x + margin, chunkMin.x + chunkWorldSize - margin, (float)random.NextDouble());
            float y = Mathf.Lerp(chunkMin.y + margin, chunkMin.y + chunkWorldSize - margin, (float)random.NextDouble());
            Vector2 position = new(x, y);
            if (Vector2.Distance(position, _runContext.SpawnPosition) < _config.StartClearRadius + _specialDiscoveryConfig.EncasedRadius)
            {
                return null;
            }

            return new SpecialDepositData
            {
                WorldPosition = position,
                Definition = definition,
                Tier = tierBand.IceTier,
                Health = tierBand.IceTier.Durability * _specialDiscoveryConfig.IceDurabilityMultiplier,
                Destroyed = false
            };
        }

        /// <summary>
        /// 현재 거리에서 등장 가능한 특수 화물 중 SpawnWeight 비율로 하나를 선택한다.
        /// </summary>
        private SpecialCargoDefinition PickWeightedSpecialCargo(float distance, System.Random random)
        {
            float totalWeight = 0f;
            for (int i = 0; i < _specialCargoCatalog.Definitions.Count; i++)
            {
                SpecialCargoDefinition definition = _specialCargoCatalog.Definitions[i];
                if (definition != null && distance >= definition.MinimumSpawnDistance)
                {
                    totalWeight += definition.SpawnWeight;
                }
            }

            if (totalWeight <= 0f)
            {
                return null;
            }

            float roll = (float)random.NextDouble() * totalWeight;
            SpecialCargoDefinition lastEligible = null;
            for (int i = 0; i < _specialCargoCatalog.Definitions.Count; i++)
            {
                SpecialCargoDefinition definition = _specialCargoCatalog.Definitions[i];
                if (definition == null || distance < definition.MinimumSpawnDistance)
                {
                    continue;
                }

                lastEligible = definition;
                roll -= definition.SpawnWeight;
                if (roll <= 0f)
                {
                    return definition;
                }
            }

            return lastEligible;
        }

        /// <summary>
        /// 청크 거리와 자원 등장 가중치를 기준으로 연결된 여러 블럭으로 구성된 자원 지대를 최대 하나 생성한다.
        /// </summary>
        private DepositClusterData TryGenerateDepositCluster(Vector2Int coordinate, System.Random random)
        {
            if (random.NextDouble() > _config.ResourceDepositChancePerChunk || _config.Resources == null || _config.Resources.Count == 0)
            {
                return null;
            }

            int chunkSize = _config.ChunkSize;
            float chunkWorldSize = chunkSize * _config.CellSize;
            Vector2 chunkMin = new(coordinate.x * chunkWorldSize, coordinate.y * chunkWorldSize);
            Vector2 chunkCenter = chunkMin + Vector2.one * (chunkWorldSize * 0.5f);
            float centerDistance = Vector2.Distance(chunkCenter, _runContext.SpawnPosition);
            if (centerDistance < _config.StartClearRadius + _config.LargeDepositRadius)
            {
                return null;
            }

            ResourceDefinition resource = PickWeightedResource(centerDistance, random);
            if (resource == null)
            {
                return null;
            }

            IceWorldGenerationConfig.DistanceIceBand tierBand = _config.GetBandForTier(resource.IceTier);
            if (tierBand?.IceTier == null)
            {
                return null;
            }

            int targetBlockCount = GetClusterBlockCount(resource, random);
            float spacing = Mathf.Max(_config.CellSize, _config.LargeDepositRadius * RESOURCE_CLUSTER_SPACING_MULTIPLIER);
            float blockMargin = _config.LargeDepositRadius + _config.CellSize * 0.25f;
            if (!TryBuildClusterLayout(targetBlockCount, chunkWorldSize, blockMargin, spacing, random, out List<Vector2Int> offsets))
            {
                return null;
            }

            GetOffsetBounds(offsets, out Vector2Int minimumOffset, out Vector2Int maximumOffset);
            float minOriginX = chunkMin.x + blockMargin - minimumOffset.x * spacing;
            float maxOriginX = chunkMin.x + chunkWorldSize - blockMargin - maximumOffset.x * spacing;
            float minOriginY = chunkMin.y + blockMargin - minimumOffset.y * spacing;
            float maxOriginY = chunkMin.y + chunkWorldSize - blockMargin - maximumOffset.y * spacing;
            if (minOriginX > maxOriginX || minOriginY > maxOriginY)
            {
                return null;
            }

            for (int attempt = 0; attempt < RESOURCE_CLUSTER_LAYOUT_ATTEMPTS; attempt++)
            {
                Vector2 origin = new(
                    Mathf.Lerp(minOriginX, maxOriginX, (float)random.NextDouble()),
                    Mathf.Lerp(minOriginY, maxOriginY, (float)random.NextDouble()));

                if (!IsClusterPlacementValid(resource, origin, offsets, spacing))
                {
                    continue;
                }

                DepositClusterData cluster = new()
                {
                    WorldCenter = CalculateClusterWorldCenter(origin, offsets, spacing),
                    Resource = resource,
                    Tier = tierBand.IceTier
                };

                int minYield = Mathf.Max(1, _config.ResourceYieldRange.x);
                int maxYield = Mathf.Max(minYield, _config.ResourceYieldRange.y);
                for (int i = 0; i < offsets.Count; i++)
                {
                    Vector2 position = origin + new Vector2(offsets[i].x * spacing, offsets[i].y * spacing);
                    cluster.Blocks.Add(new DepositBlockData
                    {
                        WorldPosition = position,
                        YieldAmount = random.Next(minYield, maxYield + 1),
                        Health = tierBand.IceTier.Durability,
                        Destroyed = false
                    });
                }

                return cluster;
            }

            return null;
        }

        /// <summary>
        /// 자원 정의에 지정된 등급별 지대 크기 범위에서 이번 지대의 블럭 수를 결정한다.
        /// </summary>
        private static int GetClusterBlockCount(ResourceDefinition resource, System.Random random)
        {
            Vector2Int range = resource.DepositClusterSizeRange;
            int minimum = Mathf.Max(5, range.x);
            int maximum = Mathf.Max(minimum, range.y);
            return random.Next(minimum, maximum + 1);
        }

        /// <summary>
        /// 4방향 인접 블럭만 추가하는 연결 성장 방식으로 불규칙한 자원 지대 논리 좌표를 생성한다.
        /// </summary>
        private static bool TryBuildClusterLayout(int targetCount, float chunkWorldSize, float margin, float spacing, System.Random random, out List<Vector2Int> result)
        {
            result = new List<Vector2Int>(targetCount) { Vector2Int.zero };
            HashSet<Vector2Int> occupied = new() { Vector2Int.zero };
            List<Vector2Int> candidates = new();
            int maxSpanSlots = Mathf.Max(2, Mathf.FloorToInt((chunkWorldSize - margin * 2f) / spacing) + 1);

            while (result.Count < targetCount)
            {
                candidates.Clear();
                for (int i = 0; i < result.Count; i++)
                {
                    Vector2Int source = result[i];
                    for (int directionIndex = 0; directionIndex < CARDINAL_DIRECTIONS.Length; directionIndex++)
                    {
                        Vector2Int candidate = source + CARDINAL_DIRECTIONS[directionIndex];
                        if (occupied.Contains(candidate) || candidates.Contains(candidate))
                        {
                            continue;
                        }

                        if (!WouldFitClusterBounds(result, candidate, maxSpanSlots))
                        {
                            continue;
                        }

                        candidates.Add(candidate);
                    }
                }

                if (candidates.Count == 0)
                {
                    return false;
                }

                Vector2Int selected = candidates[random.Next(0, candidates.Count)];
                occupied.Add(selected);
                result.Add(selected);
            }

            return result.Count >= targetCount;
        }

        /// <summary>
        /// 새 논리 블럭을 추가해도 청크에 들어갈 수 있는 최대 슬롯 폭을 넘지 않는지 검사한다.
        /// </summary>
        private static bool WouldFitClusterBounds(IReadOnlyList<Vector2Int> offsets, Vector2Int candidate, int maxSpanSlots)
        {
            int minX = candidate.x;
            int maxX = candidate.x;
            int minY = candidate.y;
            int maxY = candidate.y;
            for (int i = 0; i < offsets.Count; i++)
            {
                Vector2Int offset = offsets[i];
                minX = Mathf.Min(minX, offset.x);
                maxX = Mathf.Max(maxX, offset.x);
                minY = Mathf.Min(minY, offset.y);
                maxY = Mathf.Max(maxY, offset.y);
            }

            return maxX - minX + 1 <= maxSpanSlots && maxY - minY + 1 <= maxSpanSlots;
        }

        /// <summary>
        /// 생성된 논리 좌표의 최소/최대 범위를 계산한다.
        /// </summary>
        private static void GetOffsetBounds(IReadOnlyList<Vector2Int> offsets, out Vector2Int minimum, out Vector2Int maximum)
        {
            minimum = offsets[0];
            maximum = offsets[0];
            for (int i = 1; i < offsets.Count; i++)
            {
                Vector2Int offset = offsets[i];
                minimum = new Vector2Int(Mathf.Min(minimum.x, offset.x), Mathf.Min(minimum.y, offset.y));
                maximum = new Vector2Int(Mathf.Max(maximum.x, offset.x), Mathf.Max(maximum.y, offset.y));
            }
        }

        /// <summary>
        /// 모든 자원 블럭이 출항 안전 반경과 해당 자원의 최소 등장 거리 바깥에 위치하는지 확인한다.
        /// </summary>
        private bool IsClusterPlacementValid(ResourceDefinition resource, Vector2 origin, IReadOnlyList<Vector2Int> offsets, float spacing)
        {
            float requiredStartDistance = _config.StartClearRadius + _config.LargeDepositRadius;
            float requiredResourceDistance = resource != null ? resource.MinimumSpawnDistance : 0f;
            for (int i = 0; i < offsets.Count; i++)
            {
                Vector2 position = origin + new Vector2(offsets[i].x * spacing, offsets[i].y * spacing);
                float distance = Vector2.Distance(position, _runContext.SpawnPosition);
                if (distance < requiredStartDistance || distance < requiredResourceDistance)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 레이더가 하나의 지대를 하나의 신호로 표현하도록 모든 블럭 위치의 평균 중심을 계산한다.
        /// </summary>
        private static Vector2 CalculateClusterWorldCenter(Vector2 origin, IReadOnlyList<Vector2Int> offsets, float spacing)
        {
            Vector2 sum = Vector2.zero;
            for (int i = 0; i < offsets.Count; i++)
            {
                sum += origin + new Vector2(offsets[i].x * spacing, offsets[i].y * spacing);
            }

            return sum / Mathf.Max(1, offsets.Count);
        }

        /// <summary>
        /// 현재 거리에서 등장 가능한 6종 자원 중 SpawnWeight 비율로 하나를 선택한다.
        /// </summary>
        private ResourceDefinition PickWeightedResource(float distance, System.Random random)
        {
            float totalWeight = 0f;
            for (int i = 0; i < _config.Resources.Count; i++)
            {
                ResourceDefinition resource = _config.Resources[i];
                if (resource != null && !resource.IsFuel && distance >= resource.MinimumSpawnDistance)
                {
                    totalWeight += resource.SpawnWeight;
                }
            }

            if (totalWeight <= 0f)
            {
                return null;
            }

            float roll = (float)random.NextDouble() * totalWeight;
            ResourceDefinition lastEligible = null;
            for (int i = 0; i < _config.Resources.Count; i++)
            {
                ResourceDefinition resource = _config.Resources[i];
                if (resource == null || resource.IsFuel || distance < resource.MinimumSpawnDistance)
                {
                    continue;
                }

                lastEligible = resource;
                roll -= resource.SpawnWeight;
                if (roll <= 0f)
                {
                    return resource;
                }
            }

            return lastEligible;
        }

        /// <summary>
        /// 저장된 청크 데이터에서 Tilemap, 자원 지대, 특수 빙하 GameObject를 복원한다.
        /// </summary>
        private void InstantiateChunk(ChunkData chunk)
        {
            GameObject root = new($"IceChunk_{chunk.Coordinate.x}_{chunk.Coordinate.y}");
            root.transform.SetParent(transform, false);
            chunk.RuntimeRoot = root;

            GameObject tilemapObject = new("BreakableIceTilemap", typeof(Tilemap), typeof(TilemapRenderer), typeof(TilemapCollider2D), typeof(BreakableIceTilemap));
            tilemapObject.transform.SetParent(root.transform, false);

            Tilemap tilemap = tilemapObject.GetComponent<Tilemap>();
            TilemapRenderer renderer = tilemapObject.GetComponent<TilemapRenderer>();
            renderer.sortOrder = TilemapRenderer.SortOrder.TopRight;

            List<BreakableIceTilemap.CellSeed> seeds = new(chunk.Cells.Count);
            for (int i = 0; i < chunk.Cells.Count; i++)
            {
                CellData cellData = chunk.Cells[i];
                if (cellData.Destroyed || cellData.Health <= 0f || cellData.Tile == null || cellData.Tier == null)
                {
                    continue;
                }

                tilemap.SetTile(cellData.Cell, cellData.Tile);
                seeds.Add(new BreakableIceTilemap.CellSeed(cellData.Cell, cellData.Tier, cellData.Health));
            }

            BreakableIceTilemap breakableTilemap = tilemapObject.GetComponent<BreakableIceTilemap>();
            breakableTilemap.Initialize(seeds, (cell, health, destroyed) => HandleCellStateChanged(chunk, cell, health, destroyed));

            for (int i = 0; i < chunk.DepositClusters.Count; i++)
            {
                InstantiateDepositCluster(root.transform, chunk.DepositClusters[i]);
            }

            for (int i = 0; i < chunk.SpecialDeposits.Count; i++)
            {
                SpecialDepositData specialDeposit = chunk.SpecialDeposits[i];
                if (!specialDeposit.Destroyed && specialDeposit.Health > 0f)
                {
                    InstantiateSpecialDeposit(root.transform, specialDeposit);
                }
            }
        }

        /// <summary>
        /// 자원 지대당 레이더 신호 하나와 남아 있는 개별 자원 빙하 블럭들을 조립한다.
        /// </summary>
        private void InstantiateDepositCluster(Transform parent, DepositClusterData cluster)
        {
            if (cluster?.Resource == null || cluster.Tier == null)
            {
                return;
            }

            int remainingBlocks = CountRemainingDepositBlocks(cluster);
            if (remainingBlocks <= 0)
            {
                return;
            }

            int runtimeClusterId = _nextRuntimeClusterId++;
            GameObject clusterRoot = new($"ResourceZone_{cluster.Resource.DisplayName}");
            clusterRoot.transform.SetParent(parent, false);
            clusterRoot.transform.position = cluster.WorldCenter;

            CircleCollider2D radarCollider = clusterRoot.AddComponent<CircleCollider2D>();
            radarCollider.radius = 0.35f;
            radarCollider.isTrigger = true;

            RadarTarget radarTarget = clusterRoot.AddComponent<RadarTarget>();
            radarTarget.Initialize(RadarTargetCategory.Resource, RadarTargetPrecision.ApproximateDirection);

            ResourceDepositClusterRuntime clusterRuntime = clusterRoot.AddComponent<ResourceDepositClusterRuntime>();
            clusterRuntime.Initialize(runtimeClusterId, remainingBlocks);

            for (int i = 0; i < cluster.Blocks.Count; i++)
            {
                DepositBlockData block = cluster.Blocks[i];
                if (!block.Destroyed && block.Health > 0f)
                {
                    InstantiateDepositBlock(clusterRoot.transform, cluster, block, runtimeClusterId, i);
                }
            }
        }

        /// <summary>
        /// 아직 파괴되지 않은 자원 지대 블럭 수를 계산한다.
        /// </summary>
        private static int CountRemainingDepositBlocks(DepositClusterData cluster)
        {
            int count = 0;
            for (int i = 0; i < cluster.Blocks.Count; i++)
            {
                DepositBlockData block = cluster.Blocks[i];
                if (!block.Destroyed && block.Health > 0f)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// 자원 지대의 한 블럭을 독립 HP와 독립 드랍량을 가진 대형 빙하 GameObject로 만든다.
        /// </summary>
        private void InstantiateDepositBlock(Transform parent, DepositClusterData cluster, DepositBlockData block, int runtimeClusterId, int blockIndex)
        {
            GameObject depositObject = new($"ResourceIce_{cluster.Resource.DisplayName}_{blockIndex + 1:00}");
            depositObject.transform.SetParent(parent, true);
            depositObject.transform.position = block.WorldPosition;
            depositObject.transform.localScale = Vector3.one * (_config.LargeDepositRadius * 2f);

            SpriteRenderer spriteRenderer = depositObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = _largeIceSprite != null ? _largeIceSprite : PocRuntimeSpriteLibrary.Square;
            spriteRenderer.color = cluster.Resource.DebugColor;
            spriteRenderer.sortingOrder = 5;

            CircleCollider2D collider = depositObject.AddComponent<CircleCollider2D>();
            collider.radius = 0.5f;

            LargeIceChunk largeIce = depositObject.AddComponent<LargeIceChunk>();
            largeIce.Initialize(cluster.Tier, block.Health, (health, destroyed) =>
            {
                block.Health = health;
                block.Destroyed = destroyed;
            });

            ResourceDeposit resourceDeposit = depositObject.AddComponent<ResourceDeposit>();
            resourceDeposit.Initialize(cluster.Resource, block.YieldAmount, runtimeClusterId);
        }

        /// <summary>
        /// 얼어붙은 거대 자원/전리품을 대형 빙하로 만들고 정확한 위치 레이더 신호와 해방 후 회수 모듈을 조립한다.
        /// </summary>
        private void InstantiateSpecialDeposit(Transform parent, SpecialDepositData deposit)
        {
            if (deposit?.Definition == null || _specialDiscoveryConfig == null)
            {
                return;
            }

            GameObject depositObject = new($"FrozenSpecial_{deposit.Definition.DisplayName}");
            depositObject.transform.SetParent(parent, false);
            depositObject.transform.position = deposit.WorldPosition;
            depositObject.transform.localScale = Vector3.one * (_specialDiscoveryConfig.EncasedRadius * 2f);

            SpriteRenderer spriteRenderer = depositObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = _largeIceSprite != null ? _largeIceSprite : PocRuntimeSpriteLibrary.Square;
            spriteRenderer.color = Color.Lerp(new Color(0.55f, 0.85f, 1f, 1f), deposit.Definition.SubjectColor, 0.3f);
            spriteRenderer.sortingOrder = 6;

            CircleCollider2D collider = depositObject.AddComponent<CircleCollider2D>();
            collider.radius = 0.5f;

            LargeIceChunk largeIce = depositObject.AddComponent<LargeIceChunk>();
            largeIce.Initialize(deposit.Tier, deposit.Health, (health, destroyed) =>
            {
                deposit.Health = health;
                deposit.Destroyed = destroyed;
            });

            SpecialDiscoveryDeposit discovery = depositObject.AddComponent<SpecialDiscoveryDeposit>();
            discovery.Initialize(deposit.Definition, _specialDiscoveryConfig, _specialPickupSprite);

            RadarTarget radarTarget = depositObject.AddComponent<RadarTarget>();
            radarTarget.Initialize(
                deposit.Definition.Kind == SpecialCargoKind.Trophy ? RadarTargetCategory.Trophy : RadarTargetCategory.GiantResource,
                RadarTargetPrecision.ExactPosition);
        }

        /// <summary>
        /// Editor 생성 Sprite가 누락된 경우 대형 빙하용 공유 런타임 Sprite를 준비한다.
        /// </summary>
        private void EnsureVisualFallbacks()
        {
            if (_largeIceSprite == null)
            {
                _largeIceSprite = PocRuntimeSpriteLibrary.Square;
            }

            if (_specialPickupSprite == null)
            {
                _specialPickupSprite = PocRuntimeSpriteLibrary.Circle;
            }
        }

        /// <summary>
        /// 거리 구간의 Tile이 실제 Sprite를 갖지 못한 경우 에셋을 수정하지 않고 런타임 전용 Tile을 대신 반환한다.
        /// </summary>
        private TileBase ResolveRenderableTile(IceWorldGenerationConfig.DistanceIceBand band)
        {
            if (band == null || band.IceTier == null)
            {
                return null;
            }

            if (band.Tile is Tile standardTile && standardTile.sprite != null)
            {
                return standardTile;
            }

            if (band.Tile != null && band.Tile is not Tile)
            {
                return band.Tile;
            }

            if (_runtimeTileFallbacks.TryGetValue(band.IceTier, out Tile cachedTile) && cachedTile != null)
            {
                return cachedTile;
            }

            Tile runtimeTile = ScriptableObject.CreateInstance<Tile>();
            runtimeTile.name = $"RuntimeIceTile_Tier{band.IceTier.StrengthTier}";
            runtimeTile.sprite = PocRuntimeSpriteLibrary.Square;
            runtimeTile.color = band.IceTier.DebugColor;
            runtimeTile.colliderType = Tile.ColliderType.Grid;
            runtimeTile.hideFlags = HideFlags.HideAndDontSave;
            _runtimeTileFallbacks[band.IceTier] = runtimeTile;
            return runtimeTile;
        }

        /// <summary>
        /// Tilemap 셀 HP 변경을 영구 청크 상태에 반영해 언로드 후 재진입해도 파괴 상태를 유지한다.
        /// </summary>
        private void HandleCellStateChanged(ChunkData chunk, Vector3Int cell, float health, bool destroyed)
        {
            if (!chunk.CellLookup.TryGetValue(cell, out CellData data))
            {
                return;
            }

            data.Health = health;
            data.Destroyed = destroyed;
        }

        /// <summary>
        /// 월드 위치를 청크 좌표로 변환한다.
        /// </summary>
        private Vector2Int WorldToChunk(Vector2 worldPosition)
        {
            float chunkWorldSize = _config.ChunkSize * _config.CellSize;
            return new Vector2Int(
                Mathf.FloorToInt(worldPosition.x / chunkWorldSize),
                Mathf.FloorToInt(worldPosition.y / chunkWorldSize));
        }

        /// <summary>
        /// Grid 셀 중심의 월드 좌표를 반환한다.
        /// </summary>
        private Vector2 CellToWorldCenter(Vector3Int cell)
        {
            return _grid != null ? (Vector2)_grid.GetCellCenterWorld(cell) : new Vector2((cell.x + 0.5f) * _config.CellSize, (cell.y + 0.5f) * _config.CellSize);
        }

        /// <summary>
        /// 런 시드와 정수 청크 좌표를 빠르게 혼합해 청크 전용 시드를 만든다.
        /// </summary>
        private static int CombineSeed(int seed, int x, int y)
        {
            unchecked
            {
                int hash = seed;
                hash = hash * HASH_MULTIPLIER ^ x;
                hash = hash * HASH_MULTIPLIER ^ y;
                return hash;
            }
        }

        /// <summary>
        /// 현재 런의 모든 런타임 청크 GameObject와 저장 상태를 제거한다.
        /// </summary>
        private void ClearAllChunks()
        {
            foreach (KeyValuePair<Vector2Int, ChunkData> pair in _chunks)
            {
                if (pair.Value.RuntimeRoot != null)
                {
                    Destroy(pair.Value.RuntimeRoot);
                }
            }

            _chunks.Clear();
            _unloadBuffer.Clear();
        }
    }
}
