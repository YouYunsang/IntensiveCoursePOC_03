using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 쇄빙선이 실제로 지나간 위치를 일정 거리마다 기록해 화물선에 이벤트로 전달한다.
    /// </summary>
    public sealed class ShipPathRecorder : MonoBehaviour
    {
        [SerializeField, Tooltip("화물선 추종에 사용할 경로 샘플 간격 데이터입니다.")]
        private CargoConfig _cargoConfig;

        private Vector2 _lastSamplePosition;
        private bool _hasSample;
        private RunState _runState = RunState.AtBase;

        /// <summary>
        /// 런 시작과 상태 변경 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.RunStarted += HandleRunStarted;
            GameplayEvents.RunStateChanged += HandleRunStateChanged;
        }

        /// <summary>
        /// 비활성화 시 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.RunStarted -= HandleRunStarted;
            GameplayEvents.RunStateChanged -= HandleRunStateChanged;
        }

        /// <summary>
        /// 탐험 중 일정 거리 이상 이동했을 때만 새 경로 점을 발행한다.
        /// </summary>
        private void Update()
        {
            if ((_runState != RunState.Exploring && _runState != RunState.Returning) || _cargoConfig == null)
            {
                return;
            }

            Vector2 current = transform.position;
            if (!_hasSample || Vector2.Distance(current, _lastSamplePosition) >= _cargoConfig.PathSampleDistance)
            {
                _lastSamplePosition = current;
                _hasSample = true;
                GameplayEvents.RaiseShipPathPointAdded(current);
            }
        }

        /// <summary>
        /// 새 런 시작 시 첫 추종 경로 점을 출항 위치에 등록한다.
        /// </summary>
        private void HandleRunStarted(RunStartContext context)
        {
            _lastSamplePosition = context.SpawnPosition;
            _hasSample = true;
            GameplayEvents.RaiseShipPathPointAdded(context.SpawnPosition);
        }

        /// <summary>
        /// 현재 런 상태를 저장한다.
        /// </summary>
        private void HandleRunStateChanged(RunState state)
        {
            _runState = state;
        }
    }
}
