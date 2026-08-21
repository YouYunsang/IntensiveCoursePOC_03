using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 탐험 중 귀환 요청을 확인 팝업으로 중재하고 확인된 요청만 런 시스템에 전달한다.
    /// </summary>
    public sealed class ReturnFlowViewModel : MonoBehaviour
    {
        // 현재 런 상태를 캐시해 탐험 외 상태에서 귀환 팝업이 열리지 않게 한다.
        private RunState _runState = RunState.AtBase;
        // 귀환 확인 팝업 표시 여부다.
        private bool _isConfirmationVisible;

        /// <summary>
        /// 런 상태와 귀환 확인 UI 의도 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.RunStateChanged += HandleRunStateChanged;
            PocUiEvents.ReturnConfirmationRequested += HandleConfirmationRequested;
            PocUiEvents.ReturnConfirmed += HandleReturnConfirmed;
            PocUiEvents.ReturnCanceled += HandleReturnCanceled;
            PocUiEvents.RefreshRequested += Publish;
        }

        /// <summary>
        /// 비활성화 시 등록한 모든 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.RunStateChanged -= HandleRunStateChanged;
            PocUiEvents.ReturnConfirmationRequested -= HandleConfirmationRequested;
            PocUiEvents.ReturnConfirmed -= HandleReturnConfirmed;
            PocUiEvents.ReturnCanceled -= HandleReturnCanceled;
            PocUiEvents.RefreshRequested -= Publish;
        }

        /// <summary>
        /// 모든 View가 활성화된 뒤 초기 팝업 숨김 상태를 발행한다.
        /// </summary>
        private void Start()
        {
            Publish();
        }

        /// <summary>
        /// 탐험 상태가 끝나면 열려 있던 귀환 확인 팝업을 자동으로 닫는다.
        /// </summary>
        private void HandleRunStateChanged(RunState state)
        {
            _runState = state;
            if (_runState != RunState.Exploring)
            {
                _isConfirmationVisible = false;
            }

            Publish();
        }

        /// <summary>
        /// 탐험 중에만 귀환 확인 팝업을 표시한다.
        /// </summary>
        private void HandleConfirmationRequested()
        {
            if (_runState != RunState.Exploring)
            {
                return;
            }

            _isConfirmationVisible = true;
            Publish();
        }

        /// <summary>
        /// 확인 버튼 입력 시 팝업을 닫고 실제 즉시 귀환 요청을 런 시스템에 전달한다.
        /// </summary>
        private void HandleReturnConfirmed()
        {
            if (!_isConfirmationVisible || _runState != RunState.Exploring)
            {
                return;
            }

            _isConfirmationVisible = false;
            Publish();
            GameplayEvents.RequestRunReturn();
        }

        /// <summary>
        /// 취소 입력 시 게임 상태를 변경하지 않고 확인 팝업만 닫는다.
        /// </summary>
        private void HandleReturnCanceled()
        {
            if (!_isConfirmationVisible)
            {
                return;
            }

            _isConfirmationVisible = false;
            Publish();
        }

        /// <summary>
        /// 현재 귀환 확인 팝업 표시 상태를 View에 전달한다.
        /// </summary>
        private void Publish()
        {
            PocUiEvents.RaiseReturnConfirmationChanged(new ReturnConfirmationPresentation(_isConfirmationVisible));
        }
    }
}
