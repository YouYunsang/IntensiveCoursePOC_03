using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// POC 런 상태 머신과 출항/귀환/실패 흐름을 관리한다.
    /// </summary>
    public sealed class RunManager : MonoBehaviour
    {
        private const int RUN_SEED_STEP = 104729;
        [SerializeField, Tooltip("런 내구도/귀환/시드 관련 설정입니다.")]
        private RunConfig _config;

        [SerializeField, Tooltip("POC 출항 지점의 월드 좌표입니다.")]
        private Vector2 _spawnPosition = Vector2.zero;

        // 명시적인 런 상태로 탐험/귀환/정산 흐름을 관리한다.
        private RunState _state = RunState.AtBase;
        // 런마다 다른 절차 생성 시드를 만들기 위한 실행 횟수다.
        private int _runIndex;
        // 귀환 허용 최소 거리를 검증하기 위한 최고 탐사 거리다.
        private float _furthestDistance;
        // 필수 SO 누락 상태에서 조용히 입력을 무시하지 않도록 런 설정 유효성을 캐시한다.
        private bool _isConfigurationValid;

        public RunState State => _state;
        public float FurthestDistance => _furthestDistance;

        /// <summary>
        /// 영구 진행 데이터를 초기화한다.
        /// </summary>
        private void Awake()
        {
            ProgressionRuntime.EnsureLoaded();
            _isConfigurationValid = _config != null;
            if (!_isConfigurationValid)
            {
                Debug.LogError("[Icebreaker POC] RunManager.RunConfig reference is missing. Run Tools > Icebreaker POC > Create or Refresh POC Scene to repair the generated scene.", this);
            }
        }

        /// <summary>
        /// 런 시작/완료/실패 요청과 쇄빙선 위치 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.RunStartRequested += StartNewRun;
            GameplayEvents.RunReturnRequested += BeginReturn;
            GameplayEvents.RunCompleteRequested += CompleteRun;
            GameplayEvents.RunFailureRequested += FailRun;
            GameplayEvents.ShipPoseChanged += HandleShipPoseChanged;
        }

        /// <summary>
        /// 비활성화 시 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.RunStartRequested -= StartNewRun;
            GameplayEvents.RunReturnRequested -= BeginReturn;
            GameplayEvents.RunCompleteRequested -= CompleteRun;
            GameplayEvents.RunFailureRequested -= FailRun;
            GameplayEvents.ShipPoseChanged -= HandleShipPoseChanged;
        }

        /// <summary>
        /// 씬 시작 시 기지 상태를 먼저 발행한다.
        /// </summary>
        private void Start()
        {
            ChangeState(RunState.AtBase);
            if (!_isConfigurationValid)
            {
                GameplayEvents.RaisePocMessage("RUN CONFIG MISSING - regenerate the POC scene from the Tools menu.");
                return;
            }

            GameplayEvents.RaisePocMessage("Click DEPART to start. Enter and 1/2/3 shortcuts remain available.");
        }

        /// <summary>
        /// 기지에서 새 런을 시작하고 모든 런타임 시스템에 동일 시드/출항 위치를 전달한다.
        /// </summary>
        private void StartNewRun()
        {
            if (_state == RunState.Exploring || _state == RunState.Returning || _state == RunState.Completing)
            {
                return;
            }

            if (!_isConfigurationValid || _config == null)
            {
                Debug.LogError("[Icebreaker POC] Cannot start run because RunConfig is missing.", this);
                GameplayEvents.RaisePocMessage("Cannot depart: RunConfig is missing. Regenerate the POC scene.");
                return;
            }

            _runIndex++;
            _furthestDistance = 0f;
            int baseSeed = _config.Seed != 0 ? _config.Seed : System.Environment.TickCount;
            int runSeed = unchecked(baseSeed + _runIndex * RUN_SEED_STEP);

            ChangeState(RunState.Exploring);
            GameplayEvents.RaiseRunStarted(new RunStartContext(_runIndex, runSeed, _spawnPosition));
            GameplayEvents.RaisePocMessage($"Run {_runIndex} 출항. R로 귀환을 확정하면 귀환 중에는 연료를 소비하지 않습니다.");
        }

        /// <summary>
        /// 탐험을 종료하고 신규 쇄빙/수집 없이 개척한 길을 따라 연료 소모 없이 귀환하는 단계로 전환한다.
        /// </summary>
        private void BeginReturn()
        {
            if (_state != RunState.Exploring || _config == null)
            {
                return;
            }

            if (_furthestDistance < _config.MinimumTravelDistanceBeforeReturn)
            {
                GameplayEvents.RaisePocMessage($"귀환 확정 전 최소 {_config.MinimumTravelDistanceBeforeReturn:0}m 이상 탐사해야 합니다.");
                return;
            }

            ChangeState(RunState.Returning);
            GameplayEvents.RaisePocMessage("귀환 모드: 연료 소비와 신규 쇄빙/자원 수집이 중단됩니다. 개척한 길로 귀환 지점까지 이동하세요.");
        }

        /// <summary>
        /// 최소 탐사 거리를 충족한 상태에서 귀환 지점에 도착하면 정상 정산 후 기지 상태로 전환한다.
        /// </summary>
        private void CompleteRun()
        {
            if ((_state != RunState.Exploring && _state != RunState.Returning) || _config == null)
            {
                return;
            }

            if (_furthestDistance < _config.MinimumTravelDistanceBeforeReturn)
            {
                GameplayEvents.RaisePocMessage($"아직 탐사 거리가 부족합니다. 최소 {_config.MinimumTravelDistanceBeforeReturn:0}m 이상 이동하세요.");
                return;
            }

            ChangeState(RunState.Completing);
            GameplayEvents.RaiseRunCompleted();
            ChangeState(RunState.AtBase);
            GameplayEvents.RaisePocMessage("귀환 완료. 이번 런의 화물이 기지 창고에 정산되었습니다.");
        }

        /// <summary>
        /// 연료 또는 선체 내구도가 0이 되면 POC 규칙대로 런 화물을 전부 잃고 기지로 복귀한다.
        /// </summary>
        private void FailRun()
        {
            if (_state != RunState.Exploring)
            {
                return;
            }

            ChangeState(RunState.Failed);
            GameplayEvents.RaiseRunFailed();
            ChangeState(RunState.AtBase);
            GameplayEvents.RaisePocMessage("탐사 실패. 이번 런에서 획득한 화물을 모두 잃었습니다.");
        }

        /// <summary>
        /// 현재 쇄빙선이 출항 지점에서 가장 멀리 도달한 거리를 기록한다.
        /// </summary>
        private void HandleShipPoseChanged(Vector2 position, Vector2 forward)
        {
            if (_state != RunState.Exploring)
            {
                return;
            }

            _furthestDistance = Mathf.Max(_furthestDistance, Vector2.Distance(position, _spawnPosition));
        }

        /// <summary>
        /// 중복 상태 이벤트를 막고 새로운 런 상태를 전체 시스템에 발행한다.
        /// </summary>
        private void ChangeState(RunState state)
        {
            if (_state == state)
            {
                GameplayEvents.RaiseRunStateChanged(state);
                return;
            }

            _state = state;
            GameplayEvents.RaiseRunStateChanged(_state);
        }
    }
}
