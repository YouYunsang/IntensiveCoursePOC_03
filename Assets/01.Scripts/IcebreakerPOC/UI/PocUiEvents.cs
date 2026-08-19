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
        public static event Action DepartRequested;
        public static event Action<UpgradeType> UpgradeRequested;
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
            DepartRequested = null;
            UpgradeRequested = null;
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
        /// 출항 버튼이 기지 ViewModel에 출항 의도를 전달한다.
        /// </summary>
        public static void RequestDepart() => DepartRequested?.Invoke();

        /// <summary>
        /// 업그레이드 버튼이 기지 ViewModel에 구매 의도를 전달한다.
        /// </summary>
        public static void RequestUpgrade(UpgradeType type) => UpgradeRequested?.Invoke(type);

        /// <summary>
        /// 늦게 활성화된 View가 최신 프레젠테이션 재발행을 요청한다.
        /// </summary>
        public static void RequestRefresh() => RefreshRequested?.Invoke();
    }
}
