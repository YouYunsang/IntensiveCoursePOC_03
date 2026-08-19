using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 쇄빙선 선체 내구도와 POC 실패 조건을 관리한다.
    /// </summary>
    public sealed class IcebreakerHull : MonoBehaviour
    {
        [SerializeField, Tooltip("런 공통 내구도 데이터입니다.")]
        private RunConfig _config;

        private float _currentHull;
        private RunState _runState = RunState.AtBase;

        public float CurrentHull => _currentHull;
        public float MaxHull => _config != null ? _config.MaxHull : 0f;

        /// <summary>
        /// 새 런과 상태 변경 이벤트를 구독한다.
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
        /// 빙하 충돌로 받은 피해를 적용하고 0이 되면 런 실패를 요청한다.
        /// </summary>
        public void ApplyDamage(float amount)
        {
            if (_runState != RunState.Exploring || amount <= 0f || _currentHull <= 0f)
            {
                return;
            }

            _currentHull = Mathf.Max(0f, _currentHull - amount);
            PublishHull();
            if (_currentHull <= Mathf.Epsilon)
            {
                GameplayEvents.RequestRunFailure();
            }
        }

        /// <summary>
        /// 새 런 시작 시 선체를 최대 내구도로 복구한다.
        /// </summary>
        private void HandleRunStarted(RunStartContext context)
        {
            if (_config == null)
            {
                return;
            }

            _currentHull = _config.MaxHull;
            PublishHull();
        }

        /// <summary>
        /// 현재 런 상태를 저장한다.
        /// </summary>
        private void HandleRunStateChanged(RunState state)
        {
            _runState = state;
        }

        /// <summary>
        /// 선체 표시 계층에 현재 내구도를 전달한다.
        /// </summary>
        private void PublishHull()
        {
            GameplayEvents.RaiseHullChanged(_currentHull, MaxHull);
        }
    }
}
