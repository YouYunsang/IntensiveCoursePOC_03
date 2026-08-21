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
                Debug.LogError("[쇄빙선 POC] RunManager의 RunConfig 참조가 누락되었습니다. Unity 상단 Tools > Icebreaker POC > Create or Refresh POC Scene 메뉴를 실행해 생성 씬을 복구하세요.", this);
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
                GameplayEvents.RaisePocMessage("탐사 설정이 누락되었습니다. Unity 상단 Tools 메뉴에서 POC 씬을 다시 생성하세요.");
                return;
            }

            GameplayEvents.RaisePocMessage("출항 버튼을 눌러 탐사를 시작하세요. 엔터 키와 숫자 1/2/3 단축키도 사용할 수 있습니다.");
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
                Debug.LogError("[쇄빙선 POC] RunConfig가 누락되어 탐사를 시작할 수 없습니다.", this);
                GameplayEvents.RaisePocMessage("출항할 수 없습니다. 탐사 설정이 누락되었습니다. POC 씬을 다시 생성하세요.");
                return;
            }

            _runIndex++;
            _furthestDistance = 0f;
            int baseSeed = _config.Seed != 0 ? _config.Seed : System.Environment.TickCount;
            int runSeed = unchecked(baseSeed + _runIndex * RUN_SEED_STEP);

            ChangeState(RunState.Exploring);
            GameplayEvents.RaiseRunStarted(new RunStartContext(_runIndex, runSeed, _spawnPosition));
            GameplayEvents.RaisePocMessage($"{_runIndex}번째 탐사를 시작했습니다. R 또는 귀환 버튼으로 즉시 귀환할 수 있습니다.");
        }

        /// <summary>
        /// 확인된 귀환 요청을 받으면 쇄빙선과 자원선을 출항 지점으로 즉시 이동시키고 정상 정산을 수행한다.
        /// </summary>
        private void BeginReturn()
        {
            if (_state != RunState.Exploring || _config == null)
            {
                return;
            }

            ChangeState(RunState.Returning);
            GameplayEvents.RaiseRunReturnTeleportRequested(_spawnPosition);
            CompleteRun();
        }

        /// <summary>
        /// 정상 귀환 요청을 정산하고 기지 상태로 전환한다.
        /// </summary>
        private void CompleteRun()
        {
            if (_state != RunState.Returning || _config == null)
            {
                return;
            }

            ChangeState(RunState.Completing);
            GameplayEvents.RaiseRunCompleted();
            ChangeState(RunState.AtBase);
            GameplayEvents.RaisePocMessage("귀환 완료. 이번 탐사에서 획득한 화물을 기지 창고에 정산했습니다.");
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
            GameplayEvents.RaiseRunReturnTeleportRequested(_spawnPosition);
            GameplayEvents.RaiseRunFailed();
            ChangeState(RunState.AtBase);
            GameplayEvents.RaisePocMessage("탐사 실패. 이번 탐사에서 획득한 화물을 모두 잃었습니다.");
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
