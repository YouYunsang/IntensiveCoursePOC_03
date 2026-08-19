using System.Collections.Generic;
using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 전시대에 등록된 전리품의 품질을 반영해 한 런 종료마다 골드를 생성한다.
    /// </summary>
    public sealed class TrophyIncomeService : MonoBehaviour
    {
        [SerializeField, Tooltip("전리품 ID를 수익 데이터로 변환하는 특수 화물 카탈로그입니다.")]
        private SpecialCargoCatalog _catalog;

        private bool _paidForCurrentRun;

        /// <summary>
        /// 런 시작/종료 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.RunStarted += HandleRunStarted;
            GameplayEvents.RunCompleted += HandleRunEnded;
            GameplayEvents.RunFailed += HandleRunEnded;
        }

        /// <summary>
        /// 비활성화 시 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.RunStarted -= HandleRunStarted;
            GameplayEvents.RunCompleted -= HandleRunEnded;
            GameplayEvents.RunFailed -= HandleRunEnded;
        }

        /// <summary>
        /// 새 런의 전리품 수익 정산 플래그를 초기화한다.
        /// </summary>
        private void HandleRunStarted(RunStartContext context)
        {
            _paidForCurrentRun = false;
        }

        /// <summary>
        /// 한 런당 한 번만 현재 전시품의 품질 보정 수익을 계산해 골드를 지급한다.
        /// </summary>
        private void HandleRunEnded()
        {
            if (_paidForCurrentRun || _catalog == null)
            {
                return;
            }

            _paidForCurrentRun = true;
            IReadOnlyList<SpecialCargoRecord> records = ProgressionRuntime.GetSpecialCargoSnapshot();
            int totalGold = 0;
            for (int i = 0; i < records.Count; i++)
            {
                SpecialCargoRecord record = records[i];
                if (record.Kind != SpecialCargoKind.Trophy || record.State != SpecialCargoStorageState.Displayed)
                {
                    continue;
                }

                TrophyDefinition trophy = _catalog.FindById(record.DefinitionId) as TrophyDefinition;
                if (trophy == null)
                {
                    continue;
                }

                totalGold += Mathf.Max(0, Mathf.RoundToInt(trophy.GoldPerRun * record.Quality));
            }

            if (totalGold > 0)
            {
                ProgressionRuntime.AddGold(totalGold);
            }
        }
    }
}
