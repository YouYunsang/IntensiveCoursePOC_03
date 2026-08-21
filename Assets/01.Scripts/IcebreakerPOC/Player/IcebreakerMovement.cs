using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 쇄빙선의 관성, 전후진, 선회 물리만 담당한다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class IcebreakerMovement : MonoBehaviour
    {
        [SerializeField, Tooltip("쇄빙선 이동 수치 데이터입니다.")]
        private ShipMovementConfig _config;

        [SerializeField, Tooltip("같은 GameObject의 Rigidbody2D입니다. Reset에서 자동 연결됩니다.")]
        private Rigidbody2D _rigidbody;

        private Vector2 _moveInput;
        private float _longitudinalSpeed;
        private RunState _runState = RunState.AtBase;

        public float NormalizedThrottle => Mathf.Abs(_moveInput.y);
        public float CurrentSpeed => _rigidbody != null ? _rigidbody.linearVelocity.magnitude : 0f;

        /// <summary>
        /// Inspector에서 컴포넌트를 추가할 때 자기 참조를 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _rigidbody = GetComponent<Rigidbody2D>();
        }

        /// <summary>
        /// 런타임 안전을 위해 누락된 자기 컴포넌트만 보완한다.
        /// </summary>
        private void Awake()
        {
            if (_rigidbody == null)
            {
                _rigidbody = GetComponent<Rigidbody2D>();
            }
        }

        /// <summary>
        /// 런 시작과 상태 변경 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.RunStarted += HandleRunStarted;
            GameplayEvents.RunReturnTeleportRequested += HandleReturnTeleportRequested;
            GameplayEvents.RunStateChanged += HandleRunStateChanged;
        }

        /// <summary>
        /// 비활성화 시 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.RunStarted -= HandleRunStarted;
            GameplayEvents.RunReturnTeleportRequested -= HandleReturnTeleportRequested;
            GameplayEvents.RunStateChanged -= HandleRunStateChanged;
        }

        /// <summary>
        /// Controller가 Update에서 읽은 입력값을 물리 계층에 전달한다.
        /// </summary>
        public void SetMoveInput(Vector2 input)
        {
            _moveInput = IsDriveState(_runState) ? Vector2.ClampMagnitude(input, 1f) : Vector2.zero;
        }

        /// <summary>
        /// 물리 틱에서 관성 기반 속도와 회전을 갱신한다.
        /// </summary>
        private void FixedUpdate()
        {
            if (_config == null || _rigidbody == null)
            {
                return;
            }

            UpdateLongitudinalSpeed(Time.fixedDeltaTime);
            UpdateVelocity(Time.fixedDeltaTime);
            UpdateRotation(Time.fixedDeltaTime);
        }

        /// <summary>
        /// 전진/후진 입력과 가속/감속 수치로 목표 종방향 속도를 계산한다.
        /// </summary>
        private void UpdateLongitudinalSpeed(float deltaTime)
        {
            float throttle = _moveInput.y;
            float targetSpeed = throttle >= 0f
                ? throttle * _config.MaxForwardSpeed
                : throttle * _config.MaxReverseSpeed;

            float rate = Mathf.Abs(throttle) > Mathf.Epsilon ? _config.Acceleration : _config.Deceleration;
            _longitudinalSpeed = Mathf.MoveTowards(_longitudinalSpeed, targetSpeed, rate * deltaTime);
        }

        /// <summary>
        /// 종방향 추진력과 측면 미끄러짐 억제를 Rigidbody 속도에 반영한다.
        /// </summary>
        private void UpdateVelocity(float deltaTime)
        {
            Vector2 forward = transform.up;
            Vector2 right = transform.right;
            Vector2 velocity = _rigidbody.linearVelocity;
            float lateralSpeed = Vector2.Dot(velocity, right);
            Vector2 lateralVelocity = right * lateralSpeed;
            Vector2 desiredVelocity = forward * _longitudinalSpeed;

            velocity -= lateralVelocity * Mathf.Clamp01(_config.LateralGrip * deltaTime);
            _rigidbody.linearVelocity = Vector2.Lerp(velocity, desiredVelocity, Mathf.Clamp01(_config.VelocityResponse * deltaTime));
        }

        /// <summary>
        /// 현재 이동 속도에 비례하되 정지 상태에서도 일부 선회가 가능하도록 회전을 적용한다.
        /// </summary>
        private void UpdateRotation(float deltaTime)
        {
            float normalizedSpeed = Mathf.Clamp01(Mathf.Abs(_longitudinalSpeed) / Mathf.Max(_config.MaxForwardSpeed, Mathf.Epsilon));
            float turnFactor = Mathf.Lerp(_config.StationaryTurnFactor, 1f, normalizedSpeed);
            float rotationDelta = -_moveInput.x * _config.TurnSpeed * turnFactor * deltaTime;
            _rigidbody.MoveRotation(_rigidbody.rotation + rotationDelta);
        }

        /// <summary>
        /// 새 런 시작 시 출항 지점으로 위치와 속도를 초기화한다.
        /// </summary>
        private void HandleRunStarted(RunStartContext context)
        {
            if (_rigidbody == null)
            {
                return;
            }

            _rigidbody.position = context.SpawnPosition;
            _rigidbody.linearVelocity = Vector2.zero;
            _rigidbody.angularVelocity = 0f;
            _rigidbody.rotation = 0f;
            _longitudinalSpeed = 0f;
        }

        /// <summary>
        /// 귀환 확정 시 쇄빙선을 기지 출항 위치로 즉시 이동시키고 모든 물리 속도를 제거한다.
        /// </summary>
        private void HandleReturnTeleportRequested(Vector2 basePosition)
        {
            if (_rigidbody == null)
            {
                return;
            }

            _rigidbody.position = basePosition;
            _rigidbody.linearVelocity = Vector2.zero;
            _rigidbody.angularVelocity = 0f;
            _rigidbody.rotation = 0f;
            _moveInput = Vector2.zero;
            _longitudinalSpeed = 0f;
        }

        /// <summary>
        /// 탐험 외 상태에서는 추진 입력과 잔여 속도를 제거한다.
        /// </summary>
        private void HandleRunStateChanged(RunState state)
        {
            _runState = state;
            if (!IsDriveState(state))
            {
                _moveInput = Vector2.zero;
                _longitudinalSpeed = 0f;
            }
        }

        /// <summary>
        /// 탐험과 귀환 중에는 운전을 허용한다.
        /// </summary>
        private static bool IsDriveState(RunState state)
        {
            return state == RunState.Exploring || state == RunState.Returning;
        }
    }
}
