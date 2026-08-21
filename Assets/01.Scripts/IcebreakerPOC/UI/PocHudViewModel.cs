using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 게임 시스템 이벤트를 HUD용 문자열/표시 데이터로 변환해 View가 원본 데이터를 직접 알지 않게 한다.
    /// </summary>
    public sealed class PocHudViewModel : MonoBehaviour
    {
        private const float HUD_REFRESH_INTERVAL = 0.1f;
        [SerializeField, Tooltip("기지 창고 자원 ID를 표시 이름으로 변환하기 위한 POC 월드 데이터입니다.")]
        private IceWorldGenerationConfig _worldConfig;

        private readonly StringBuilder _builder = new(512);
        private RunState _runState = RunState.AtBase;
        private float _fuelCurrent;
        private float _fuelMax;
        private float _hullCurrent;
        private float _hullMax;
        private float _cargoCurrent;
        private float _cargoMax;
        private CargoSnapshot _cargoSnapshot;
        private string _message = string.Empty;
        private bool _isDirty = true;
        private float _nextRefreshTime;

        public event Action Changed;
        public string StatusText { get; private set; } = string.Empty;
        public string MessageText => _message;

        /// <summary>
        /// 게임 이벤트와 영구 진행 변경 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.RunStateChanged += HandleRunStateChanged;
            GameplayEvents.FuelChanged += HandleFuelChanged;
            GameplayEvents.HullChanged += HandleHullChanged;
            GameplayEvents.CargoChanged += HandleCargoChanged;
            GameplayEvents.UpgradeChanged += HandleUpgradeChanged;
            GameplayEvents.PocMessageRaised += HandlePocMessage;
            ProgressionRuntime.Changed += HandleProgressionChanged;
            _isDirty = true;
            RebuildStatus();
        }

        /// <summary>
        /// 비활성화 시 모든 이벤트 구독을 정리한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.RunStateChanged -= HandleRunStateChanged;
            GameplayEvents.FuelChanged -= HandleFuelChanged;
            GameplayEvents.HullChanged -= HandleHullChanged;
            GameplayEvents.CargoChanged -= HandleCargoChanged;
            GameplayEvents.UpgradeChanged -= HandleUpgradeChanged;
            GameplayEvents.PocMessageRaised -= HandlePocMessage;
            ProgressionRuntime.Changed -= HandleProgressionChanged;
        }

        /// <summary>
        /// 런 상태 변경을 HUD 상태 문자열에 반영한다.
        /// </summary>
        private void HandleRunStateChanged(RunState state)
        {
            _runState = state;
            _isDirty = true;
        }

        /// <summary>
        /// 연료 게이지 값을 HUD 모델에 저장한다.
        /// </summary>
        private void HandleFuelChanged(float current, float max)
        {
            _fuelCurrent = current;
            _fuelMax = max;
            _isDirty = true;
        }

        /// <summary>
        /// 선체 내구도 값을 HUD 모델에 저장한다.
        /// </summary>
        private void HandleHullChanged(float current, float max)
        {
            _hullCurrent = current;
            _hullMax = max;
            _isDirty = true;
        }

        /// <summary>
        /// 화물 무게와 종류별 수량 스냅샷을 HUD 모델에 저장한다.
        /// </summary>
        private void HandleCargoChanged(CargoSnapshot snapshot)
        {
            _cargoSnapshot = snapshot;
            _cargoCurrent = snapshot?.CurrentWeight ?? 0f;
            _cargoMax = snapshot?.MaxWeight ?? 0f;
            _isDirty = true;
        }

        /// <summary>
        /// 업그레이드 구매 후 레벨 표시를 갱신한다.
        /// </summary>
        private void HandleUpgradeChanged(UpgradeType type, int level)
        {
            _isDirty = true;
        }

        /// <summary>
        /// 기지 창고 변경 후 자원 표시를 갱신한다.
        /// </summary>
        private void HandleProgressionChanged()
        {
            _isDirty = true;
        }

        /// <summary>
        /// 시스템 안내/실패/업그레이드 메시지를 별도 HUD 문구로 보관한다.
        /// </summary>
        private void HandlePocMessage(string message)
        {
            _message = message ?? string.Empty;
            Changed?.Invoke();
        }

        /// <summary>
        /// HUD 문자열 재생성을 일정 주기로 모아 빈번한 연료 이벤트에 따른 GC 할당을 줄인다.
        /// </summary>
        private void Update()
        {
            if (!_isDirty || Time.unscaledTime < _nextRefreshTime)
            {
                return;
            }

            _nextRefreshTime = Time.unscaledTime + HUD_REFRESH_INTERVAL;
            RebuildStatus();
        }

        /// <summary>
        /// 현재 런/화물/영구 성장 상태를 하나의 POC 상태 텍스트로 재구성한다.
        /// </summary>
        private void RebuildStatus()
        {
            ProgressionRuntime.EnsureLoaded();
            _builder.Clear();
            _builder.Append("쇄빙선 테스트\n");
            _builder.Append("상태: ").Append(GetRunStateDisplayName(_runState)).Append('\n');
            _builder.Append("연료: ").Append(_fuelCurrent.ToString("0.0")).Append(" / ").Append(_fuelMax.ToString("0.0")).Append('\n');
            _builder.Append("선체: ").Append(_hullCurrent.ToString("0.0")).Append(" / ").Append(_hullMax.ToString("0.0")).Append('\n');
            _builder.Append("화물: ").Append(_cargoCurrent.ToString("0.0")).Append(" / ").Append(_cargoMax.ToString("0.0")).Append(" kg\n");
            _builder.Append("엔진 레벨 ").Append(ProgressionRuntime.GetUpgradeLevel(UpgradeType.Engine));
            _builder.Append(" | 쇄빙기 레벨 ").Append(ProgressionRuntime.GetUpgradeLevel(UpgradeType.Breaker));
            _builder.Append(" | 자원선 레벨 ").Append(ProgressionRuntime.GetUpgradeLevel(UpgradeType.CargoCapacity)).Append('\n');

            AppendRunCargo();
            AppendBaseResources();

            _builder.Append("\n조작법\n");
            _builder.Append("W/S 또는 ↑/↓: 전진/후진 | A/D 또는 ←/→: 선회\n");
            _builder.Append("엔터 키: 출항 | R: 귀환 확인 | 기지 1/2/3: 엔진/쇄빙기/자원선 업그레이드\n");
            _builder.Append("[ / ]: 버릴 화물 선택 | 백스페이스: 1개 버리기 | F8: 테스트 자원 지급 | F9: 세이브 초기화");

            StatusText = _builder.ToString();
            _isDirty = false;
            Changed?.Invoke();
        }

        /// <summary>
        /// 현재 런의 화물 수량을 상태 텍스트에 추가한다.
        /// </summary>
        private void AppendRunCargo()
        {
            if (_cargoSnapshot?.ItemCounts == null || _cargoSnapshot.ItemCounts.Count == 0)
            {
                _builder.Append("탐사 화물: 비어 있음\n");
                return;
            }

            _builder.Append("탐사 화물: ");
            bool first = true;
            foreach (KeyValuePair<string, int> pair in _cargoSnapshot.ItemCounts)
            {
                if (!first)
                {
                    _builder.Append(" / ");
                }

                _builder.Append(GetDisplayName(pair.Key)).Append(' ').Append(pair.Value);
                first = false;
            }

            _builder.Append('\n');
        }

        /// <summary>
        /// 기지에 영구 저장된 6종 자원 수량을 상태 텍스트에 추가한다.
        /// </summary>
        private void AppendBaseResources()
        {
            if (_worldConfig?.Resources == null)
            {
                return;
            }

            _builder.Append("기지: ");
            for (int i = 0; i < _worldConfig.Resources.Count; i++)
            {
                ResourceDefinition resource = _worldConfig.Resources[i];
                if (resource == null)
                {
                    continue;
                }

                if (i > 0)
                {
                    _builder.Append(" / ");
                }

                _builder.Append(resource.DisplayName).Append(' ').Append(ProgressionRuntime.GetResourceAmount(resource.Id));
            }

            _builder.Append('\n');
        }

        /// <summary>
        /// 자원 ID에 대응하는 표시 이름을 POC 자원 목록에서 찾는다.
        /// </summary>
        private string GetDisplayName(string resourceId)
        {
            if (_worldConfig?.Resources != null)
            {
                for (int i = 0; i < _worldConfig.Resources.Count; i++)
                {
                    ResourceDefinition resource = _worldConfig.Resources[i];
                    if (resource != null && string.Equals(resource.Id, resourceId, StringComparison.Ordinal))
                    {
                        return resource.DisplayName;
                    }
                }
            }

            return "알 수 없는 자원";
        }

        /// <summary>
        /// 내부 런 상태를 한국어 사용자 표시 이름으로 변환한다.
        /// </summary>
        private static string GetRunStateDisplayName(RunState state)
        {
            return state switch
            {
                RunState.AtBase => "기지",
                RunState.Exploring => "탐험 중",
                RunState.Returning => "귀환 처리 중",
                RunState.Completing => "정산 중",
                RunState.Failed => "탐사 실패",
                _ => "알 수 없음"
            };
        }
    }
}
