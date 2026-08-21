using System;
using System.Collections.Generic;
using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 서로 다른 GameObject 간 직접 참조를 피하기 위한 런타임 이벤트 허브다.
    /// </summary>
    public static class GameplayEvents
    {
        public static event Action<RunStartContext> RunStarted;
        public static event Action RunCompleted;
        public static event Action RunFailed;
        public static event Action<RunState> RunStateChanged;
        public static event Action<Vector2, Vector2> ShipPoseChanged;
        public static event Action<Vector2> ShipPathPointAdded;
        public static event Action<Vector2> RunReturnTeleportRequested;
        public static event Action<Vector2, int> IceDestroyed;
        public static event Action<float> IceImpactFeedback;
        public static event Action<IceBreakParticleRequest> IceBreakParticleRequested;
        public static event Action<ResourceBurstRequest> ResourceBurstRequested;
        public static event Action<int> ResourceDepositBlockDestroyed;
        public static event Action<CargoMagnetPulse> CargoMagnetPulsed;
        public static event Action<CargoSnapshot> CargoChanged;
        public static event Action<float, float> FuelChanged;
        public static event Action<float, float> HullChanged;
        public static event Action<IReadOnlyList<RadarDetection>> RadarScanUpdated;
        public static event Action<UpgradeType> UpgradeRequested;
        public static event Action<UpgradeType, int> UpgradeChanged;
        public static event Action<string> PocMessageRaised;
        public static event Action RunStartRequested;
        public static event Action RunReturnRequested;
        public static event Action RunCompleteRequested;
        public static event Action RunFailureRequested;

        /// <summary>
        /// Domain Reload 옵션과 무관하게 플레이 진입 시 정적 이벤트를 초기화한다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            RunStarted = null;
            RunCompleted = null;
            RunFailed = null;
            RunStateChanged = null;
            ShipPoseChanged = null;
            ShipPathPointAdded = null;
            RunReturnTeleportRequested = null;
            IceDestroyed = null;
            IceImpactFeedback = null;
            IceBreakParticleRequested = null;
            ResourceBurstRequested = null;
            ResourceDepositBlockDestroyed = null;
            CargoMagnetPulsed = null;
            CargoChanged = null;
            FuelChanged = null;
            HullChanged = null;
            RadarScanUpdated = null;
            UpgradeRequested = null;
            UpgradeChanged = null;
            PocMessageRaised = null;
            RunStartRequested = null;
            RunReturnRequested = null;
            RunCompleteRequested = null;
            RunFailureRequested = null;
        }

        /// <summary>
        /// 새 런 시작을 알린다.
        /// </summary>
        public static void RaiseRunStarted(RunStartContext context) => RunStarted?.Invoke(context);

        /// <summary>
        /// 정상 귀환으로 런이 종료되었음을 알린다.
        /// </summary>
        public static void RaiseRunCompleted() => RunCompleted?.Invoke();

        /// <summary>
        /// 실패로 런이 종료되었음을 알린다.
        /// </summary>
        public static void RaiseRunFailed() => RunFailed?.Invoke();

        /// <summary>
        /// 런 상태 변경을 표시 계층과 시스템에 전달한다.
        /// </summary>
        public static void RaiseRunStateChanged(RunState state) => RunStateChanged?.Invoke(state);

        /// <summary>
        /// 쇄빙선의 현재 위치와 전방 방향을 전달한다.
        /// </summary>
        public static void RaiseShipPoseChanged(Vector2 position, Vector2 forward) => ShipPoseChanged?.Invoke(position, forward);

        /// <summary>
        /// 화물선이 따라갈 개척 경로 점을 전달한다.
        /// </summary>
        public static void RaiseShipPathPointAdded(Vector2 position) => ShipPathPointAdded?.Invoke(position);

        /// <summary>
        /// 정상 귀환 확정 시 쇄빙선과 자원선이 기지 출항 위치로 즉시 이동하도록 요청한다.
        /// </summary>
        public static void RaiseRunReturnTeleportRequested(Vector2 basePosition) => RunReturnTeleportRequested?.Invoke(basePosition);

        /// <summary>
        /// 빙하 한 단위가 완전히 파괴되었음을 알린다.
        /// </summary>
        public static void RaiseIceDestroyed(Vector2 worldPosition, int tier) => IceDestroyed?.Invoke(worldPosition, tier);

        /// <summary>
        /// 쇄빙 충돌 피드백 강도를 카메라와 연출 시스템에 전달한다.
        /// </summary>
        public static void RaiseIceImpactFeedback(float intensity) => IceImpactFeedback?.Invoke(intensity);

        /// <summary>
        /// 쇄빙 접촉점과 표면 방향을 IceBreakParticle 연출 시스템에 전달한다.
        /// </summary>
        public static void RaiseIceBreakParticleRequested(IceBreakParticleRequest request) => IceBreakParticleRequested?.Invoke(request);

        /// <summary>
        /// 자원 파편 묶음 생성 요청을 전달한다.
        /// </summary>
        public static void RaiseResourceBurstRequested(ResourceBurstRequest request) => ResourceBurstRequested?.Invoke(request);

        /// <summary>
        /// 자원 지대의 개별 자원 빙하 블럭이 파괴되었음을 해당 런타임 지대에 알린다.
        /// </summary>
        public static void RaiseResourceDepositBlockDestroyed(int runtimeClusterId) => ResourceDepositBlockDestroyed?.Invoke(runtimeClusterId);

        /// <summary>
        /// 화물선 자석 상태를 필드 픽업에 전달한다.
        /// </summary>
        public static void RaiseCargoMagnetPulse(CargoMagnetPulse pulse) => CargoMagnetPulsed?.Invoke(pulse);

        /// <summary>
        /// 화물 인벤토리 변경 스냅샷을 전달한다.
        /// </summary>
        public static void RaiseCargoChanged(CargoSnapshot snapshot) => CargoChanged?.Invoke(snapshot);

        /// <summary>
        /// 현재 연료량 변경을 전달한다.
        /// </summary>
        public static void RaiseFuelChanged(float current, float max) => FuelChanged?.Invoke(current, max);

        /// <summary>
        /// 현재 선체 내구도 변경을 전달한다.
        /// </summary>
        public static void RaiseHullChanged(float current, float max) => HullChanged?.Invoke(current, max);

        /// <summary>
        /// 레이더 스캔 결과를 표시 계층으로 전달한다.
        /// </summary>
        public static void RaiseRadarScanUpdated(IReadOnlyList<RadarDetection> detections) => RadarScanUpdated?.Invoke(detections);

        /// <summary>
        /// 업그레이드 구매 요청을 전달한다.
        /// </summary>
        public static void RaiseUpgradeRequested(UpgradeType type) => UpgradeRequested?.Invoke(type);

        /// <summary>
        /// 업그레이드 레벨 변경을 관련 시스템에 전달한다.
        /// </summary>
        public static void RaiseUpgradeChanged(UpgradeType type, int newLevel) => UpgradeChanged?.Invoke(type, newLevel);

        /// <summary>
        /// POC 디버그 안내 메시지를 HUD에 전달한다.
        /// </summary>
        public static void RaisePocMessage(string message) => PocMessageRaised?.Invoke(message);

        /// <summary>
        /// 기지 입력이 RunManager에 새 출항을 요청한다.
        /// </summary>
        public static void RequestRunStart() => RunStartRequested?.Invoke();

        /// <summary>
        /// 플레이어가 확인 팝업에서 귀환을 확정한 뒤 즉시 기지 복귀를 요청한다.
        /// </summary>
        public static void RequestRunReturn() => RunReturnRequested?.Invoke();

        /// <summary>
        /// 귀환 지점이 RunManager에 정상 귀환 처리를 요청한다.
        /// </summary>
        public static void RequestRunComplete() => RunCompleteRequested?.Invoke();

        /// <summary>
        /// 연료 또는 선체 시스템이 RunManager에 실패 처리를 요청한다.
        /// </summary>
        public static void RequestRunFailure() => RunFailureRequested?.Invoke();
    }

    /// <summary>
    /// 화물 저장처럼 즉시 성공 여부가 필요한 명령을 단일 핸들러로 중계한다.
    /// </summary>
    public static class CargoCommandBus
    {
        private static Func<CargoItemDefinition, int, bool> _storeHandler;
        private static Func<string, int, bool> _dropHandler;

        /// <summary>
        /// 플레이 시작 시 기존 핸들러를 제거한다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetHandlers()
        {
            _storeHandler = null;
            _dropHandler = null;
        }

        /// <summary>
        /// 현재 런의 화물 인벤토리 핸들러를 등록한다.
        /// </summary>
        public static void Register(Func<CargoItemDefinition, int, bool> storeHandler, Func<string, int, bool> dropHandler)
        {
            _storeHandler = storeHandler;
            _dropHandler = dropHandler;
        }

        /// <summary>
        /// 등록된 화물 인벤토리 핸들러를 안전하게 해제한다.
        /// </summary>
        public static void Unregister(Func<CargoItemDefinition, int, bool> storeHandler, Func<string, int, bool> dropHandler)
        {
            if (_storeHandler == storeHandler)
            {
                _storeHandler = null;
            }

            if (_dropHandler == dropHandler)
            {
                _dropHandler = null;
            }
        }

        /// <summary>
        /// 자원을 화물칸에 적재할 수 있는지 요청한다.
        /// </summary>
        public static bool TryStore(CargoItemDefinition definition, int amount)
        {
            return _storeHandler != null && _storeHandler.Invoke(definition, amount);
        }

        /// <summary>
        /// 지정 자원을 화물칸에서 버리도록 요청한다.
        /// </summary>
        public static bool TryDrop(string resourceId, int amount)
        {
            return _dropHandler != null && _dropHandler.Invoke(resourceId, amount);
        }
    }

    /// <summary>
    /// 연료 픽업이 플레이어 GameObject를 직접 참조하지 않고 충전을 요청하게 한다.
    /// </summary>
    public static class FuelCommandBus
    {
        private static Func<float, bool> _refuelHandler;

        /// <summary>
        /// 플레이 진입 시 정적 핸들러를 초기화한다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetHandler()
        {
            _refuelHandler = null;
        }

        /// <summary>
        /// 현재 연료 시스템의 충전 핸들러를 등록한다.
        /// </summary>
        public static void Register(Func<float, bool> handler)
        {
            _refuelHandler = handler;
        }

        /// <summary>
        /// 현재 연료 시스템의 충전 핸들러를 해제한다.
        /// </summary>
        public static void Unregister(Func<float, bool> handler)
        {
            if (_refuelHandler == handler)
            {
                _refuelHandler = null;
            }
        }

        /// <summary>
        /// 연료 회복을 요청하고 실제 회복 여부를 반환한다.
        /// </summary>
        public static bool TryRefuel(float amount)
        {
            return _refuelHandler != null && _refuelHandler.Invoke(amount);
        }
    }
}
