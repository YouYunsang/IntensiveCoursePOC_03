using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 기지에서 3종 영구 업그레이드 구매 요청을 검증하고 진행 데이터에 반영한다.
    /// </summary>
    public sealed class UpgradeService : MonoBehaviour
    {
        [SerializeField, Tooltip("업그레이드 단계별 비용 데이터입니다.")]
        private UpgradeCatalog _catalog;

        private RunState _runState = RunState.AtBase;

        /// <summary>
        /// 진행 데이터를 미리 로드한다.
        /// </summary>
        private void Awake()
        {
            ProgressionRuntime.EnsureLoaded();
        }

        /// <summary>
        /// 업그레이드 요청과 런 상태 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.UpgradeRequested += HandleUpgradeRequested;
            GameplayEvents.RunStateChanged += HandleRunStateChanged;
        }

        /// <summary>
        /// 비활성화 시 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.UpgradeRequested -= HandleUpgradeRequested;
            GameplayEvents.RunStateChanged -= HandleRunStateChanged;
        }

        /// <summary>
        /// 현재 런 상태를 캐시해 탐험 중 업그레이드를 막는다.
        /// </summary>
        private void HandleRunStateChanged(RunState state)
        {
            _runState = state;
        }

        /// <summary>
        /// 비용과 최대 레벨을 검사한 뒤 구매를 수행한다.
        /// </summary>
        private void HandleUpgradeRequested(UpgradeType type)
        {
            if (_runState != RunState.AtBase)
            {
                GameplayEvents.RaisePocMessage("업그레이드는 기지에서만 가능합니다.");
                return;
            }

            if (_catalog == null)
            {
                GameplayEvents.RaisePocMessage("업그레이드 설정 데이터가 지정되지 않았습니다.");
                return;
            }

            int currentLevel = ProgressionRuntime.GetUpgradeLevel(type);
            UpgradeCatalog.UpgradeLevelCost nextCost = _catalog.GetNextCost(type, currentLevel);
            if (nextCost == null)
            {
                GameplayEvents.RaisePocMessage($"{GetUpgradeDisplayName(type)} 업그레이드가 최대 레벨입니다.");
                return;
            }

            if (!ProgressionRuntime.TrySpend(nextCost.Costs))
            {
                GameplayEvents.RaisePocMessage($"{GetUpgradeDisplayName(type)} 업그레이드에 필요한 자원이 부족합니다.");
                return;
            }

            int nextLevel = currentLevel + 1;
            ProgressionRuntime.SetUpgradeLevel(type, nextLevel);
            GameplayEvents.RaiseUpgradeChanged(type, nextLevel);
            GameplayEvents.RaisePocMessage($"{GetUpgradeDisplayName(type)} 레벨 {nextLevel} 업그레이드를 완료했습니다.");
        }

        /// <summary>
        /// 업그레이드 종류를 사용자에게 표시할 한국어 이름으로 변환한다.
        /// </summary>
        private static string GetUpgradeDisplayName(UpgradeType type)
        {
            return type switch
            {
                UpgradeType.Engine => "엔진",
                UpgradeType.Breaker => "쇄빙기",
                UpgradeType.CargoCapacity => "자원선",
                _ => "업그레이드"
            };
        }
    }
}
