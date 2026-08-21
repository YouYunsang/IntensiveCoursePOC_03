using System;
using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// UI View와 ViewModel이 다른 GameObject를 직접 참조하지 않도록 표시 데이터와 UI 의도를 중계한다.
    /// </summary>
    public static class PocUiEvents
    {
        public static event Action<BaseMenuPresentation> BaseMenuChanged;
        public static event Action<UpgradeCardPresentation> UpgradeCardChanged;
        public static event Action<ExplorationHudPresentation> ExplorationHudChanged;
        public static event Action<BaseOperationsPresentation> BaseOperationsChanged;
        public static event Action<ProcessingSessionPresentation> ProcessingSessionChanged;
        public static event Action<ProcessingCellPresentation> ProcessingCellChanged;
        public static event Action<ReturnConfirmationPresentation> ReturnConfirmationChanged;
        public static event Action<DebugResourcePresentation> DebugResourceChanged;
        public static event Action<CargoInventoryPresentation> CargoInventoryChanged;
        public static event Action<CargoDropMenuPresentation> CargoDropMenuChanged;
        public static event Action DepartRequested;
        public static event Action<UpgradeType> UpgradeRequested;
        public static event Action<BaseOperationsAction> BaseOperationsActionRequested;
        public static event Action<string> BeginProcessingRequested;
        public static event Action ProcessingCancelRequested;
        public static event Action ReturnConfirmationRequested;
        public static event Action ReturnConfirmed;
        public static event Action ReturnCanceled;
        public static event Action<Vector2, bool> ProcessingPointerChanged;
        public static event Action<DebugResourceActionRequest> DebugResourceActionRequested;
        public static event Action<string> CargoDropMenuRequested;
        public static event Action<CargoDropAction> CargoDropActionRequested;
        public static event Action RefreshRequested;

        /// <summary>
        /// Domain Reload 설정과 무관하게 UI 정적 이벤트를 플레이 진입 시 초기화한다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            BaseMenuChanged = null;
            UpgradeCardChanged = null;
            ExplorationHudChanged = null;
            BaseOperationsChanged = null;
            ProcessingSessionChanged = null;
            ProcessingCellChanged = null;
            ReturnConfirmationChanged = null;
            DebugResourceChanged = null;
            CargoInventoryChanged = null;
            CargoDropMenuChanged = null;
            DepartRequested = null;
            UpgradeRequested = null;
            BaseOperationsActionRequested = null;
            BeginProcessingRequested = null;
            ProcessingCancelRequested = null;
            ReturnConfirmationRequested = null;
            ReturnConfirmed = null;
            ReturnCanceled = null;
            ProcessingPointerChanged = null;
            DebugResourceActionRequested = null;
            CargoDropMenuRequested = null;
            CargoDropActionRequested = null;
            RefreshRequested = null;
        }

        /// <summary>
        /// 기지 화면 표시 데이터를 구독 중인 View에 전달한다.
        /// </summary>
        public static void RaiseBaseMenuChanged(BaseMenuPresentation presentation) => BaseMenuChanged?.Invoke(presentation);

        /// <summary>
        /// 업그레이드 카드 한 장의 표시 데이터를 구독 중인 View에 전달한다.
        /// </summary>
        public static void RaiseUpgradeCardChanged(UpgradeCardPresentation presentation) => UpgradeCardChanged?.Invoke(presentation);

        /// <summary>
        /// 탐험 HUD 표시 데이터를 구독 중인 View에 전달한다.
        /// </summary>
        public static void RaiseExplorationHudChanged(ExplorationHudPresentation presentation) => ExplorationHudChanged?.Invoke(presentation);

        /// <summary>
        /// 기지 특수 화물 패널의 최신 표시 데이터를 View에 전달한다.
        /// </summary>
        public static void RaiseBaseOperationsChanged(BaseOperationsPresentation presentation) => BaseOperationsChanged?.Invoke(presentation);

        /// <summary>
        /// 해동/드릴 작업 오버레이의 전체 세션 표시 데이터를 View에 전달한다.
        /// </summary>
        public static void RaiseProcessingSessionChanged(ProcessingSessionPresentation presentation) => ProcessingSessionChanged?.Invoke(presentation);

        /// <summary>
        /// 해동/드릴 작업 영역 한 셀의 변경만 View에 전달한다.
        /// </summary>
        public static void RaiseProcessingCellChanged(ProcessingCellPresentation presentation) => ProcessingCellChanged?.Invoke(presentation);

        /// <summary>
        /// 귀환 확인 팝업 표시 상태를 구독 중인 View에 전달한다.
        /// </summary>
        public static void RaiseReturnConfirmationChanged(ReturnConfirmationPresentation presentation) => ReturnConfirmationChanged?.Invoke(presentation);

        /// <summary>
        /// 디버그 자원 패널 표시 데이터를 구독 중인 View에 전달한다.
        /// </summary>
        public static void RaiseDebugResourceChanged(DebugResourcePresentation presentation) => DebugResourceChanged?.Invoke(presentation);

        /// <summary>
        /// 디버그 자원 버튼 또는 단축키 의도를 ViewModel에 전달한다.
        /// </summary>
        public static void RequestDebugResourceAction(DebugResourceActionRequest request) => DebugResourceActionRequested?.Invoke(request);
        /// <summary>
        /// 런 화물 목록 표시 데이터를 슬롯 View에 전달한다.
        /// </summary>
        public static void RaiseCargoInventoryChanged(CargoInventoryPresentation presentation) => CargoInventoryChanged?.Invoke(presentation);

        /// <summary>
        /// 선택한 화물의 버리기 팝업 표시 상태를 View에 전달한다.
        /// </summary>
        public static void RaiseCargoDropMenuChanged(CargoDropMenuPresentation presentation) => CargoDropMenuChanged?.Invoke(presentation);

        /// <summary>
        /// 화물 아이콘 클릭으로 특정 화물의 버리기 메뉴 표시를 요청한다.
        /// </summary>
        public static void RequestCargoDropMenu(string itemId) => CargoDropMenuRequested?.Invoke(itemId);

        /// <summary>
        /// 화물 버리기 팝업 버튼 의도를 ViewModel에 전달한다.
        /// </summary>
        public static void RequestCargoDropAction(CargoDropAction action) => CargoDropActionRequested?.Invoke(action);


        /// <summary>
        /// 출항 버튼이 기지 ViewModel에 출항 의도를 전달한다.
        /// </summary>
        public static void RequestDepart() => DepartRequested?.Invoke();

        /// <summary>
        /// 업그레이드 버튼이 기지 ViewModel에 구매 의도를 전달한다.
        /// </summary>
        public static void RequestUpgrade(UpgradeType type) => UpgradeRequested?.Invoke(type);

        /// <summary>
        /// 특수 화물/전리품 패널 버튼 의도를 기지 ViewModel에 전달한다.
        /// </summary>
        public static void RequestBaseOperationsAction(BaseOperationsAction action) => BaseOperationsActionRequested?.Invoke(action);

        /// <summary>
        /// 선택한 얼어붙은 특수 화물의 해동 작업 시작을 요청한다.
        /// </summary>
        public static void RequestBeginProcessing(string instanceId) => BeginProcessingRequested?.Invoke(instanceId);

        /// <summary>
        /// 현재 해동/드릴 작업 취소를 요청한다.
        /// </summary>
        public static void RequestProcessingCancel() => ProcessingCancelRequested?.Invoke();

        /// <summary>
        /// 탐험 HUD 또는 단축키가 귀환 확인 팝업 표시를 요청한다.
        /// </summary>
        public static void RequestReturnConfirmation() => ReturnConfirmationRequested?.Invoke();

        /// <summary>
        /// 귀환 확인 팝업의 확인 버튼 의도를 전달한다.
        /// </summary>
        public static void ConfirmReturn() => ReturnConfirmed?.Invoke();

        /// <summary>
        /// 귀환 확인 팝업의 취소 버튼 의도를 전달한다.
        /// </summary>
        public static void CancelReturn() => ReturnCanceled?.Invoke();

        /// <summary>
        /// 작업 영역의 정규화 마우스 위치와 눌림 상태를 ViewModel에 전달한다.
        /// </summary>
        public static void RaiseProcessingPointerChanged(Vector2 normalizedPosition, bool pressed) => ProcessingPointerChanged?.Invoke(normalizedPosition, pressed);

        /// <summary>
        /// 늦게 활성화된 View가 최신 프레젠테이션 재발행을 요청한다.
        /// </summary>
        public static void RequestRefresh() => RefreshRequested?.Invoke();
    }
}
