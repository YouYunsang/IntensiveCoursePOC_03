using System;
using System.Collections.Generic;
using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 런의 전체 진행 상태를 정의한다.
    /// </summary>
    public enum RunState
    {
        AtBase,
        Exploring,
        Returning,
        Completing,
        Failed
    }

    /// <summary>
    /// 업그레이드 가능한 POC 항목을 정의한다.
    /// </summary>
    public enum UpgradeType
    {
        Engine,
        Breaker,
        CargoCapacity
    }


    /// <summary>
    /// 일반 자원과 구분되는 특수 화물의 처리 종류를 정의한다.
    /// </summary>
    public enum SpecialCargoKind
    {
        GiantResource,
        Trophy
    }

    /// <summary>
    /// 기지에 정산된 특수 화물의 영구 보관 상태를 정의한다.
    /// </summary>
    public enum SpecialCargoStorageState
    {
        Frozen,
        Warehouse,
        Displayed
    }

    /// <summary>
    /// 기지 수작업 스테이션의 현재 작업 단계를 정의한다.
    /// </summary>
    public enum BaseProcessingMode
    {
        None,
        Thawing,
        Drilling
    }

    /// <summary>
    /// 레이더에 표시되는 대상의 의미를 정의한다.
    /// </summary>
    public enum RadarTargetCategory
    {
        Resource,
        GiantResource,
        Trophy
    }

    /// <summary>
    /// 레이더가 대상 위치를 어느 정도 정확하게 표현하는지 정의한다.
    /// </summary>
    public enum RadarTargetPrecision
    {
        ApproximateDirection,
        ExactPosition
    }

    /// <summary>
    /// 화물선의 추종 상태를 명시적으로 관리한다.
    /// </summary>
    public enum CargoFollowState
    {
        WaitingForPath,
        Following,
        Recovering
    }

    /// <summary>
    /// 필드 자원 픽업의 생명주기 상태를 정의한다.
    /// </summary>
    public enum ResourcePickupState
    {
        Inactive,
        Scattering,
        WaitingForMagnet,
        Attracting
    }

    /// <summary>
    /// 쇄빙 판정에 필요한 입력값을 전달한다.
    /// </summary>
    public readonly struct BreakHitContext
    {
        /// <summary>쇄빙 한 틱의 입력 데이터를 불변 값으로 구성한다.</summary>
        public BreakHitContext(Vector2 worldPoint, int breakerTier, float damagePerSecond, float deltaTime)
        {
            WorldPoint = worldPoint;
            BreakerTier = breakerTier;
            DamagePerSecond = damagePerSecond;
            DeltaTime = deltaTime;
        }

        public Vector2 WorldPoint { get; }
        public int BreakerTier { get; }
        public float DamagePerSecond { get; }
        public float DeltaTime { get; }
    }

    /// <summary>
    /// 쇄빙 판정 결과를 호출자에게 반환한다.
    /// </summary>
    public readonly struct BreakHitResult
    {
        /// <summary>쇄빙 판정 결과를 불변 값으로 구성한다.</summary>
        public BreakHitResult(bool validTarget, bool blocked, bool destroyed, int targetTier, float damageApplied)
        {
            ValidTarget = validTarget;
            Blocked = blocked;
            Destroyed = destroyed;
            TargetTier = targetTier;
            DamageApplied = damageApplied;
        }

        public bool ValidTarget { get; }
        public bool Blocked { get; }
        public bool Destroyed { get; }
        public int TargetTier { get; }
        public float DamageApplied { get; }
    }

    /// <summary>
    /// 쇄빙 접촉 위치에서 IceBreakParticle을 재생하기 위한 불변 연출 요청 데이터다.
    /// </summary>
    public readonly struct IceBreakParticleRequest
    {
        /// <summary>쇄빙 접촉점, 표면 법선, 연출 강도를 구성한다.</summary>
        public IceBreakParticleRequest(Vector2 worldPosition, Vector2 surfaceNormal, float intensity)
        {
            WorldPosition = worldPosition;
            SurfaceNormal = surfaceNormal.sqrMagnitude > Mathf.Epsilon ? surfaceNormal.normalized : Vector2.up;
            Intensity = Mathf.Clamp01(intensity);
        }

        public Vector2 WorldPosition { get; }
        public Vector2 SurfaceNormal { get; }
        public float Intensity { get; }
    }

    /// <summary>
    /// 필드에 방출할 자원 묶음을 전달한다.
    /// </summary>
    public readonly struct ResourceBurstRequest
    {
        /// <summary>자원 파편 방출 요청 값을 구성한다.</summary>
        public ResourceBurstRequest(ResourceDefinition definition, int amount, Vector2 worldPosition)
        {
            Definition = definition;
            Amount = amount;
            WorldPosition = worldPosition;
        }

        public ResourceDefinition Definition { get; }
        public int Amount { get; }
        public Vector2 WorldPosition { get; }
    }

    /// <summary>
    /// 화물선 자석의 현재 상태를 자원 픽업에 브로드캐스트한다.
    /// </summary>
    public readonly struct CargoMagnetPulse
    {
        /// <summary>화물선 자석의 한 틱 상태 값을 구성한다.</summary>
        public CargoMagnetPulse(Vector2 worldPosition, float radius, float remainingWeight)
        {
            WorldPosition = worldPosition;
            Radius = radius;
            RemainingWeight = remainingWeight;
        }

        public Vector2 WorldPosition { get; }
        public float Radius { get; }
        public float RemainingWeight { get; }
    }

    /// <summary>
    /// HUD와 다른 표시 계층이 사용할 읽기 전용 화물 스냅샷이다.
    /// </summary>
    public sealed class CargoSnapshot
    {
        /// <summary>표시 계층에 전달할 읽기 전용 화물 스냅샷을 구성한다.</summary>
        public CargoSnapshot(float currentWeight, float maxWeight, IReadOnlyDictionary<string, int> itemCounts)
        {
            CurrentWeight = currentWeight;
            MaxWeight = maxWeight;
            ItemCounts = itemCounts;
        }

        public float CurrentWeight { get; }
        public float MaxWeight { get; }
        public IReadOnlyDictionary<string, int> ItemCounts { get; }
    }

    /// <summary>
    /// 레이더 ViewModel로 전달되는 한 개의 감지 결과다.
    /// </summary>
    public readonly struct RadarDetection
    {
        /// <summary>레이더 한 개 감지 결과를 구성한다.</summary>
        public RadarDetection(Vector2 normalizedRelativePosition, RadarTargetCategory category, RadarTargetPrecision precision)
        {
            NormalizedRelativePosition = normalizedRelativePosition;
            Category = category;
            Precision = precision;
        }

        public Vector2 NormalizedRelativePosition { get; }
        public RadarTargetCategory Category { get; }
        public RadarTargetPrecision Precision { get; }
    }


    /// <summary>
    /// 세이브 내부 구현을 노출하지 않고 기지 시스템이 사용할 특수 화물 한 개의 읽기 전용 스냅샷이다.
    /// </summary>
    public sealed class SpecialCargoRecord
    {
        /// <summary>특수 화물 영구 상태를 불변 값으로 구성한다.</summary>
        public SpecialCargoRecord(string instanceId, string definitionId, SpecialCargoKind kind, SpecialCargoStorageState state, float quality)
        {
            InstanceId = instanceId;
            DefinitionId = definitionId;
            Kind = kind;
            State = state;
            Quality = Mathf.Clamp01(quality);
        }

        public string InstanceId { get; }
        public string DefinitionId { get; }
        public SpecialCargoKind Kind { get; }
        public SpecialCargoStorageState State { get; }
        public float Quality { get; }
    }

    /// <summary>
    /// 런 시작 시 필요한 초기화 정보를 전달한다.
    /// </summary>
    public readonly struct RunStartContext
    {
        /// <summary>런 시작에 필요한 공통 초기화 값을 구성한다.</summary>
        public RunStartContext(int runIndex, int seed, Vector2 spawnPosition)
        {
            RunIndex = runIndex;
            Seed = seed;
            SpawnPosition = spawnPosition;
        }

        public int RunIndex { get; }
        public int Seed { get; }
        public Vector2 SpawnPosition { get; }
    }
}
