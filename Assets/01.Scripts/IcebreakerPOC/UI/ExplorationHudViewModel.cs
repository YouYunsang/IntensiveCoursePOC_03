using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 런타임 이벤트를 탐험 HUD 전용 표시 데이터로 변환해 View가 게임 모델을 직접 읽지 않도록 한다.
    /// </summary>
    public sealed class ExplorationHudViewModel : MonoBehaviour
    {
        private const float HUD_REFRESH_INTERVAL = 0.08f;

        [SerializeField, Tooltip("화물 자원 ID를 표시 이름으로 변환하는 POC 월드 데이터입니다.")]
        private IceWorldGenerationConfig _worldConfig;

        [SerializeField, Tooltip("거대 자원/전리품 화물 ID를 표시 이름으로 변환하는 특수 화물 카탈로그입니다.")]
        private SpecialCargoCatalog _specialCargoCatalog;

        // 화물 목록 문자열 생성 시 재사용해 GC를 줄인다.
        private readonly StringBuilder _builder = new(256);
        // 현재 런 상태를 HUD 가시성 및 상태 문구에 사용한다.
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

        /// <summary>
        /// 탐험 관련 게임 이벤트와 UI 새로고침 요청을 구독한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.RunStateChanged += HandleRunStateChanged;
            GameplayEvents.FuelChanged += HandleFuelChanged;
            GameplayEvents.HullChanged += HandleHullChanged;
            GameplayEvents.CargoChanged += HandleCargoChanged;
            GameplayEvents.PocMessageRaised += HandlePocMessage;
            PocUiEvents.RefreshRequested += Publish;
            _isDirty = true;
        }

        /// <summary>
        /// 비활성화 시 모든 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.RunStateChanged -= HandleRunStateChanged;
            GameplayEvents.FuelChanged -= HandleFuelChanged;
            GameplayEvents.HullChanged -= HandleHullChanged;
            GameplayEvents.CargoChanged -= HandleCargoChanged;
            GameplayEvents.PocMessageRaised -= HandlePocMessage;
            PocUiEvents.RefreshRequested -= Publish;
        }

        /// <summary>
        /// 모든 View 활성화 이후 초기 HUD 데이터를 발행한다.
        /// </summary>
        private void Start()
        {
            Publish();
        }

        /// <summary>
        /// 빈번한 연료 이벤트를 일정 주기로 묶어 UI 갱신 횟수를 제한한다.
        /// </summary>
        private void Update()
        {
            if (!_isDirty || Time.unscaledTime < _nextRefreshTime)
            {
                return;
            }

            _nextRefreshTime = Time.unscaledTime + HUD_REFRESH_INTERVAL;
            Publish();
        }

        /// <summary>
        /// 런 상태 변화에 따라 탐험 HUD/레이더 표시 여부를 변경한다.
        /// </summary>
        private void HandleRunStateChanged(RunState state)
        {
            _runState = state;
            _isDirty = true;
            Publish();
        }

        /// <summary>
        /// 현재/최대 연료량을 HUD 모델에 저장한다.
        /// </summary>
        private void HandleFuelChanged(float current, float max)
        {
            _fuelCurrent = current;
            _fuelMax = max;
            _isDirty = true;
        }

        /// <summary>
        /// 현재/최대 선체 내구도를 HUD 모델에 저장한다.
        /// </summary>
        private void HandleHullChanged(float current, float max)
        {
            _hullCurrent = current;
            _hullMax = max;
            _isDirty = true;
        }

        /// <summary>
        /// 화물 무게와 종류별 수량을 HUD 모델에 저장한다.
        /// </summary>
        private void HandleCargoChanged(CargoSnapshot snapshot)
        {
            _cargoSnapshot = snapshot;
            _cargoCurrent = snapshot?.CurrentWeight ?? 0f;
            _cargoMax = snapshot?.MaxWeight ?? 0f;
            _isDirty = true;
        }

        /// <summary>
        /// 시스템 메시지를 탐험 하단 알림 영역에 반영한다.
        /// </summary>
        private void HandlePocMessage(string message)
        {
            _message = message ?? string.Empty;
            _isDirty = true;
            Publish();
        }

        /// <summary>
        /// 현재 캐시 값을 정규화된 게이지와 문자열로 변환해 모든 HUD View에 전달한다.
        /// </summary>
        private void Publish()
        {
            bool visible = _runState == RunState.Exploring || _runState == RunState.Returning;
            bool radarVisible = visible;
            float fuelNormalized = _fuelMax > 0f ? _fuelCurrent / _fuelMax : 0f;
            float hullNormalized = _hullMax > 0f ? _hullCurrent / _hullMax : 0f;
            float cargoNormalized = _cargoMax > 0f ? _cargoCurrent / _cargoMax : 0f;

            PocUiEvents.RaiseExplorationHudChanged(new ExplorationHudPresentation(
                visible,
                radarVisible,
                GetStateText(),
                fuelNormalized,
                $"{_fuelCurrent:0.0} / {_fuelMax:0.0}",
                hullNormalized,
                $"{_hullCurrent:0.0} / {_hullMax:0.0}",
                cargoNormalized,
                $"{_cargoCurrent:0.0} / {_cargoMax:0.0} kg",
                BuildCargoContentsText(),
                _message));

            _isDirty = false;
        }

        /// <summary>
        /// 현재 런 상태를 플레이어가 이해하기 쉬운 HUD 문구로 변환한다.
        /// </summary>
        private string GetStateText()
        {
            return _runState switch
            {
                RunState.Returning => "RETURNING - FUEL CONSUMPTION STOPPED",
                RunState.Exploring => "EXPLORING   |   R: COMMIT RETURN",
                _ => string.Empty
            };
        }

        /// <summary>
        /// 현재 적재된 자원 종류별 수량을 한 줄 화물 요약으로 만든다.
        /// </summary>
        private string BuildCargoContentsText()
        {
            if (_cargoSnapshot?.ItemCounts == null || _cargoSnapshot.ItemCounts.Count == 0)
            {
                return "Cargo hold: empty";
            }

            _builder.Clear();
            _builder.Append("Cargo hold: ");
            bool first = true;
            foreach (KeyValuePair<string, int> pair in _cargoSnapshot.ItemCounts)
            {
                if (pair.Value <= 0)
                {
                    continue;
                }

                if (!first)
                {
                    _builder.Append("   ");
                }

                _builder.Append(GetDisplayName(pair.Key)).Append(' ').Append(pair.Value);
                first = false;
            }

            return _builder.ToString();
        }

        /// <summary>
        /// 자원 ID를 POC 월드 데이터의 표시 이름으로 변환한다.
        /// </summary>
        private string GetDisplayName(string resourceId)
        {
            if (_worldConfig?.Resources != null)
            {
                for (int i = 0; i < _worldConfig.Resources.Count; i++)
                {
                    ResourceDefinition resource = _worldConfig.Resources[i];
                    if (resource != null && string.Equals(resource.Id, resourceId, System.StringComparison.Ordinal))
                    {
                        return resource.DisplayName;
                    }
                }
            }

            SpecialCargoDefinition specialCargo = _specialCargoCatalog != null ? _specialCargoCatalog.FindById(resourceId) : null;
            return specialCargo != null ? specialCargo.DisplayName : resourceId;
        }
    }
}
