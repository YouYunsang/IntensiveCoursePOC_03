using System.Collections.Generic;
using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 화염방사기 해동과 거대 자원 드릴 분해의 상태 머신/손실 규칙을 관리하고 UI에는 프레젠테이션만 전달한다.
    /// </summary>
    public sealed class BaseProcessingViewModel : MonoBehaviour
    {
        [SerializeField, Tooltip("특수 화물 ID를 실제 거대 자원/전리품 정의로 변환하는 카탈로그입니다.")]
        private SpecialCargoCatalog _catalog;

        [SerializeField, Tooltip("해동/드릴 작업 셀, 브러시, 속도, 과열 손실 설정입니다.")]
        private BaseProcessingConfig _config;

        // 현재 작업 중인 영구 특수 화물 인스턴스 ID다.
        private string _instanceId;
        // 현재 작업 중인 특수 화물 정적 정의다.
        private SpecialCargoDefinition _definition;
        // 명시적인 해동/드릴 작업 상태다.
        private BaseProcessingMode _mode = BaseProcessingMode.None;
        // 각 셀의 얼음 제거 진행도다.
        private float[] _thawProgress;
        // 해동 완료 부위에 추가 화염을 가해 누적된 손상도다.
        private float[] _damage;
        // 거대 자원 드릴 분해 진행도다.
        private float[] _drillProgress;
        // 작업 View가 전달한 마지막 정규화 포인터 위치다.
        private Vector2 _pointerPosition;
        // 마우스가 현재 눌린 상태인지 저장한다.
        private bool _pointerPressed;
        // 기지에서만 작업이 진행되도록 현재 런 상태를 저장한다.
        private RunState _runState = RunState.AtBase;
        // 이전 작업 취소에서 이미 확정된 비가역 손실을 반영하는 이번 세션 시작 품질이다.
        private float _startingQuality = 1f;

        /// <summary>
        /// 해동 시작/취소/마우스 입력과 런 상태 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            PocUiEvents.BeginProcessingRequested += HandleBeginProcessingRequested;
            PocUiEvents.ProcessingCancelRequested += CancelProcessing;
            PocUiEvents.ProcessingPointerChanged += HandlePointerChanged;
            PocUiEvents.RefreshRequested += PublishSession;
            GameplayEvents.RunStateChanged += HandleRunStateChanged;
        }

        /// <summary>
        /// 비활성화 시 모든 UI/게임 이벤트 구독을 정리한다.
        /// </summary>
        private void OnDisable()
        {
            PocUiEvents.BeginProcessingRequested -= HandleBeginProcessingRequested;
            PocUiEvents.ProcessingCancelRequested -= CancelProcessing;
            PocUiEvents.ProcessingPointerChanged -= HandlePointerChanged;
            PocUiEvents.RefreshRequested -= PublishSession;
            GameplayEvents.RunStateChanged -= HandleRunStateChanged;
        }

        /// <summary>
        /// 눌린 마우스가 작업 영역 안에 있는 동안 현재 모드의 브러시 작업을 매 프레임 적용한다.
        /// </summary>
        private void Update()
        {
            if (_mode == BaseProcessingMode.None || !_pointerPressed || _runState != RunState.AtBase || _config == null)
            {
                return;
            }

            if (_mode == BaseProcessingMode.Thawing)
            {
                ApplyThawBrush(Time.unscaledDeltaTime);
                if (IsThawComplete())
                {
                    CompleteThawPhase();
                }
            }
            else if (_mode == BaseProcessingMode.Drilling)
            {
                ApplyDrillBrush(Time.unscaledDeltaTime);
                if (IsDrillComplete())
                {
                    CompleteDrillPhase();
                }
            }

            PublishSession();
        }

        /// <summary>
        /// 선택한 Frozen 특수 화물을 검증하고 새 해동 세션을 시작한다.
        /// </summary>
        private void HandleBeginProcessingRequested(string instanceId)
        {
            if (_runState != RunState.AtBase || _catalog == null || _config == null || string.IsNullOrWhiteSpace(instanceId))
            {
                return;
            }

            IReadOnlyList<SpecialCargoRecord> records = ProgressionRuntime.GetSpecialCargoSnapshot();
            SpecialCargoRecord selected = null;
            for (int i = 0; i < records.Count; i++)
            {
                if (string.Equals(records[i].InstanceId, instanceId, System.StringComparison.Ordinal))
                {
                    selected = records[i];
                    break;
                }
            }

            if (selected == null || selected.State != SpecialCargoStorageState.Frozen)
            {
                return;
            }

            SpecialCargoDefinition definition = _catalog.FindById(selected.DefinitionId);
            if (definition == null || definition.Kind != selected.Kind)
            {
                GameplayEvents.RaisePocMessage("특수 화물 정의를 찾지 못해 해동을 시작할 수 없습니다.");
                return;
            }

            _instanceId = selected.InstanceId;
            _definition = definition;
            _mode = BaseProcessingMode.Thawing;
            _pointerPressed = false;
            _startingQuality = Mathf.Clamp01(selected.Quality);
            EnsureBuffers();
            ClearBuffers();
            PublishSession();
            PublishAllCells();
        }

        /// <summary>
        /// 작업 View의 정규화 포인터 위치와 눌림 상태를 저장한다.
        /// </summary>
        private void HandlePointerChanged(Vector2 normalizedPosition, bool pressed)
        {
            _pointerPosition = new Vector2(Mathf.Clamp01(normalizedPosition.x), Mathf.Clamp01(normalizedPosition.y));
            _pointerPressed = pressed;
        }

        /// <summary>
        /// 기지를 떠나면 진행 중 작업을 저장 변경 없이 취소해 런과 기지 상태가 섞이지 않도록 한다.
        /// </summary>
        private void HandleRunStateChanged(RunState state)
        {
            _runState = state;
            if (state != RunState.AtBase && _mode != BaseProcessingMode.None)
            {
                CancelProcessing();
            }
        }

        /// <summary>
        /// 화염 브러시 반경 안 셀의 얼음을 녹이고 이미 해동된 셀은 과열 손상을 누적한다.
        /// </summary>
        private void ApplyThawBrush(float deltaTime)
        {
            VisitBrushCells(_config.FlameBrushRadiusCells, (index, strength) =>
            {
                float oldProgress = _thawProgress[index];
                if (oldProgress < 1f - Mathf.Epsilon)
                {
                    _thawProgress[index] = Mathf.Clamp01(oldProgress + deltaTime * strength / Mathf.Max(_config.ThawSecondsPerCell, 0.02f));
                }
                else
                {
                    _damage[index] = Mathf.Clamp01(_damage[index] + deltaTime * strength * _config.OverheatDamagePerSecond);
                }

                PocUiEvents.RaiseProcessingCellChanged(new ProcessingCellPresentation(index, _thawProgress[index], _damage[index]));
            });
        }

        /// <summary>
        /// 드릴 브러시 반경 안의 회수 가능한 셀을 분해한다. 드릴 단계 자체는 추가 품질 손실을 만들지 않는다.
        /// </summary>
        private void ApplyDrillBrush(float deltaTime)
        {
            VisitBrushCells(_config.DrillBrushRadiusCells, (index, strength) =>
            {
                if (_damage[index] >= 1f - Mathf.Epsilon)
                {
                    _drillProgress[index] = 1f;
                    PocUiEvents.RaiseProcessingCellChanged(new ProcessingCellPresentation(index, 1f, _damage[index]));
                    return;
                }

                _drillProgress[index] = Mathf.Clamp01(_drillProgress[index] + deltaTime * strength / Mathf.Max(_config.DrillSecondsPerCell, 0.02f));
                PocUiEvents.RaiseProcessingCellChanged(new ProcessingCellPresentation(index, _drillProgress[index], _damage[index]));
            });
        }

        /// <summary>
        /// 현재 포인터 주변의 셀 좌표만 순회해 브러시 중심 거리에 따른 0~1 작업 강도를 콜백으로 전달한다.
        /// </summary>
        private void VisitBrushCells(float radiusCells, System.Action<int, float> visitor)
        {
            int columns = _config.Columns;
            int rows = _config.Rows;
            float centerX = _pointerPosition.x * columns - 0.5f;
            float centerY = _pointerPosition.y * rows - 0.5f;
            int minX = Mathf.Max(0, Mathf.FloorToInt(centerX - radiusCells));
            int maxX = Mathf.Min(columns - 1, Mathf.CeilToInt(centerX + radiusCells));
            int minY = Mathf.Max(0, Mathf.FloorToInt(centerY - radiusCells));
            int maxY = Mathf.Min(rows - 1, Mathf.CeilToInt(centerY + radiusCells));
            float safeRadius = Mathf.Max(0.01f, radiusCells);

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), new Vector2(centerX, centerY));
                    if (distance > safeRadius)
                    {
                        continue;
                    }

                    float strength = Mathf.Lerp(0.4f, 1f, 1f - distance / safeRadius);
                    visitor?.Invoke(y * columns + x, strength);
                }
            }
        }

        /// <summary>
        /// 모든 해동 셀이 완전히 제거되었는지 검사한다.
        /// </summary>
        private bool IsThawComplete()
        {
            for (int i = 0; i < _thawProgress.Length; i++)
            {
                if (_thawProgress[i] < 1f - Mathf.Epsilon)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 모든 회수 가능 드릴 셀이 완전히 분해되었는지 검사한다.
        /// </summary>
        private bool IsDrillComplete()
        {
            for (int i = 0; i < _drillProgress.Length; i++)
            {
                if (_damage[i] < 1f - Mathf.Epsilon && _drillProgress[i] < 1f - Mathf.Epsilon)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 전리품은 품질을 확정해 전시/창고로 보내고 거대 자원은 드릴 단계로 전환한다.
        /// </summary>
        private void CompleteThawPhase()
        {
            _pointerPressed = false;
            float quality = CalculateRecoverableQuality();
            if (_definition is TrophyDefinition trophy)
            {
                if (ProgressionRuntime.TryCompleteTrophyProcessing(_instanceId, quality))
                {
                    int income = Mathf.Max(0, Mathf.RoundToInt(trophy.GoldPerRun * quality));
                    GameplayEvents.RaisePocMessage($"{trophy.DisplayName} 해동 완료. 품질 {quality * 100f:0}% / 전시 수익 {income} Gold per run.");
                }

                EndProcessing();
                return;
            }

            if (_definition is GiantResourceDefinition)
            {
                _mode = BaseProcessingMode.Drilling;
                for (int i = 0; i < _drillProgress.Length; i++)
                {
                    _drillProgress[i] = _damage[i] >= 1f - Mathf.Epsilon ? 1f : 0f;
                }

                PublishSession();
                PublishAllCells();
            }
        }

        /// <summary>
        /// 거대 자원 드릴 완료 시 해동 손상 비율을 제외한 일반 자원을 지급하고 특수 화물 인스턴스를 소비한다.
        /// </summary>
        private void CompleteDrillPhase()
        {
            _pointerPressed = false;
            if (_definition is not GiantResourceDefinition giantResource || giantResource.OutputResource == null)
            {
                EndProcessing();
                return;
            }

            float recoverable = CalculateRecoverableQuality();
            int yieldAmount = Mathf.Max(0, Mathf.RoundToInt(giantResource.BaseYieldAmount * recoverable));
            if (ProgressionRuntime.TryConsumeProcessedGiantResource(_instanceId))
            {
                if (yieldAmount > 0)
                {
                    ProgressionRuntime.AddResource(giantResource.OutputResource.Id, yieldAmount);
                }

                GameplayEvents.RaisePocMessage($"{giantResource.DisplayName} 분해 완료. {giantResource.OutputResource.DisplayName} {yieldAmount}개 획득.");
            }

            EndProcessing();
        }

        /// <summary>
        /// 모든 셀의 과열 손상 평균을 100%에서 차감해 전리품 품질/거대 자원 회수 가능 비율을 계산한다.
        /// </summary>
        private float CalculateRecoverableQuality()
        {
            if (_damage == null || _damage.Length == 0)
            {
                return 1f;
            }

            float damageSum = 0f;
            for (int i = 0; i < _damage.Length; i++)
            {
                damageSum += _damage[i];
            }

            return Mathf.Clamp01(_startingQuality - damageSum / _damage.Length);
        }

        /// <summary>
        /// 현재 작업을 중단하고 이미 발생한 해동 손실을 Frozen 품질 상한에 저장한 뒤 기지 대기열에 남긴다.
        /// </summary>
        private void CancelProcessing()
        {
            if (_mode == BaseProcessingMode.None)
            {
                return;
            }

            _pointerPressed = false;
            if (!string.IsNullOrWhiteSpace(_instanceId))
            {
                ProgressionRuntime.TryUpdateFrozenSpecialCargoQuality(_instanceId, CalculateRecoverableQuality());
            }

            _instanceId = null;
            _definition = null;
            _mode = BaseProcessingMode.None;
            _startingQuality = 1f;
            PublishSession();
        }

        /// <summary>
        /// 성공적으로 끝난 작업의 런타임 세션 상태를 비우고 오버레이를 닫는다.
        /// </summary>
        private void EndProcessing()
        {
            _pointerPressed = false;
            _instanceId = null;
            _definition = null;
            _mode = BaseProcessingMode.None;
            _startingQuality = 1f;
            PublishSession();
        }

        /// <summary>
        /// 설정 셀 수가 바뀌었을 때만 해동/손상/드릴 버퍼를 새로 할당한다.
        /// </summary>
        private void EnsureBuffers()
        {
            int count = Mathf.Max(1, _config.CellCount);
            if (_thawProgress == null || _thawProgress.Length != count)
            {
                _thawProgress = new float[count];
                _damage = new float[count];
                _drillProgress = new float[count];
            }
        }

        /// <summary>
        /// 새 작업 시작 시 세 작업 버퍼를 0으로 초기화한다.
        /// </summary>
        private void ClearBuffers()
        {
            System.Array.Clear(_thawProgress, 0, _thawProgress.Length);
            System.Array.Clear(_damage, 0, _damage.Length);
            System.Array.Clear(_drillProgress, 0, _drillProgress.Length);
        }

        /// <summary>
        /// 현재 모드의 모든 셀 상태를 새로 활성화된 작업 View에 다시 발행한다.
        /// </summary>
        private void PublishAllCells()
        {
            if (_config == null || _mode == BaseProcessingMode.None)
            {
                return;
            }

            float[] progress = _mode == BaseProcessingMode.Thawing ? _thawProgress : _drillProgress;
            for (int i = 0; i < progress.Length; i++)
            {
                PocUiEvents.RaiseProcessingCellChanged(new ProcessingCellPresentation(i, progress[i], _damage[i]));
            }
        }

        /// <summary>
        /// 현재 작업 모드, 진행률, 손실 미리보기와 작업 대상을 오버레이 View에 발행한다.
        /// </summary>
        private void PublishSession()
        {
            if (_mode == BaseProcessingMode.None || _definition == null || _config == null)
            {
                PocUiEvents.RaiseProcessingSessionChanged(new ProcessingSessionPresentation(false, BaseProcessingMode.None, string.Empty, string.Empty, string.Empty, string.Empty, 0, 0, Color.white));
                return;
            }

            float[] progress = _mode == BaseProcessingMode.Thawing ? _thawProgress : _drillProgress;
            float progressSum = 0f;
            for (int i = 0; i < progress.Length; i++)
            {
                progressSum += progress[i];
            }

            float normalized = progress.Length > 0 ? progressSum / progress.Length : 0f;
            float quality = CalculateRecoverableQuality();
            string title = _mode == BaseProcessingMode.Thawing ? $"THAW BAY - {_definition.DisplayName}" : $"DRILL BAY - {_definition.DisplayName}";
            string instruction = _mode == BaseProcessingMode.Thawing
                ? "Hold and drag the flame across frozen cells. Heating already-cleared cells causes permanent loss."
                : "Hold and drag the drill across the exposed resource. Drill work adds no further quality loss.";
            string qualityText = _definition.Kind == SpecialCargoKind.Trophy
                ? $"TROPHY QUALITY  {quality * 100f:0.0}%"
                : $"RECOVERABLE RESOURCE  {quality * 100f:0.0}%";

            PocUiEvents.RaiseProcessingSessionChanged(new ProcessingSessionPresentation(
                true,
                _mode,
                title,
                instruction,
                $"WORK PROGRESS  {normalized * 100f:0}%",
                qualityText,
                _config.Columns,
                _config.Rows,
                _definition.SubjectColor));
        }
    }
}
