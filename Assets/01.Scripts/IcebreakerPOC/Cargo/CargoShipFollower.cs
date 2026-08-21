using System.Collections.Generic;
using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 쇄빙선이 실제로 뚫고 지나간 경로 점만 따라가며 일정 후방 거리를 유지하는 화물선 AI다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class CargoShipFollower : MonoBehaviour
    {
        private const float TARGET_REACHED_DISTANCE = 0.18f;

        [SerializeField, Tooltip("추종 거리/속도/복구 수치입니다.")]
        private CargoConfig _config;

        [SerializeField, Tooltip("같은 GameObject의 Rigidbody2D입니다. Reset에서 자동 연결됩니다.")]
        private Rigidbody2D _rigidbody;

        private readonly Queue<Vector2> _path = new();
        private CargoFollowState _state = CargoFollowState.WaitingForPath;
        private RunState _runState = RunState.AtBase;
        private Vector2 _shipPosition;
        private int _minimumBufferedPoints;

        public CargoFollowState State => _state;

        /// <summary>
        /// Inspector에서 Rigidbody2D 자기 참조를 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _rigidbody = GetComponent<Rigidbody2D>();
        }

        /// <summary>
        /// 런타임 안전을 위해 누락된 Rigidbody2D 참조를 보완한다.
        /// </summary>
        private void Awake()
        {
            _rigidbody ??= GetComponent<Rigidbody2D>();
            RecalculateBufferedPointCount();
        }

        /// <summary>
        /// 쇄빙선 포즈/경로와 런 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.ShipPoseChanged += HandleShipPoseChanged;
            GameplayEvents.ShipPathPointAdded += HandlePathPointAdded;
            GameplayEvents.RunStarted += HandleRunStarted;
            GameplayEvents.RunReturnTeleportRequested += HandleReturnTeleportRequested;
            GameplayEvents.RunStateChanged += HandleRunStateChanged;
        }

        /// <summary>
        /// 비활성화 시 모든 추종 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.ShipPoseChanged -= HandleShipPoseChanged;
            GameplayEvents.ShipPathPointAdded -= HandlePathPointAdded;
            GameplayEvents.RunStarted -= HandleRunStarted;
            GameplayEvents.RunReturnTeleportRequested -= HandleReturnTeleportRequested;
            GameplayEvents.RunStateChanged -= HandleRunStateChanged;
        }

        /// <summary>
        /// 물리 틱에서 개척 경로 버퍼를 따라 이동하고 과도한 이탈 시 안전 복구한다.
        /// </summary>
        private void FixedUpdate()
        {
            if ((_runState != RunState.Exploring && _runState != RunState.Returning) || _config == null || _rigidbody == null)
            {
                return;
            }

            float distanceToShip = Vector2.Distance(_rigidbody.position, _shipPosition);
            if (distanceToShip >= _config.RecoveryDistance && _path.Count > 0)
            {
                RecoverToPath();
                return;
            }

            if (_path.Count <= _minimumBufferedPoints)
            {
                _state = CargoFollowState.WaitingForPath;
                _rigidbody.linearVelocity = Vector2.Lerp(_rigidbody.linearVelocity, Vector2.zero, Time.fixedDeltaTime * _config.FollowSpeed);
                return;
            }

            _state = CargoFollowState.Following;
            Vector2 target = _path.Peek();
            float speedMultiplier = distanceToShip >= _config.CatchUpDistance ? _config.CatchUpSpeedMultiplier : 1f;
            float speed = _config.FollowSpeed * speedMultiplier;
            Vector2 next = Vector2.MoveTowards(_rigidbody.position, target, speed * Time.fixedDeltaTime);
            Vector2 direction = target - _rigidbody.position;

            _rigidbody.MovePosition(next);
            if (direction.sqrMagnitude > Mathf.Epsilon)
            {
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
                _rigidbody.MoveRotation(Mathf.LerpAngle(_rigidbody.rotation, angle, Mathf.Clamp01(Time.fixedDeltaTime * speed)));
            }

            if (Vector2.Distance(next, target) <= TARGET_REACHED_DISTANCE && _path.Count > _minimumBufferedPoints)
            {
                _path.Dequeue();
            }
        }

        /// <summary>
        /// 플레이어 위치를 값으로만 저장해 거리 보정 판단에 사용한다.
        /// </summary>
        private void HandleShipPoseChanged(Vector2 position, Vector2 forward)
        {
            _shipPosition = position;
        }

        /// <summary>
        /// 쇄빙선이 실제로 지난 개척 경로 점을 순서대로 큐에 추가한다.
        /// </summary>
        private void HandlePathPointAdded(Vector2 position)
        {
            _path.Enqueue(position);
        }

        /// <summary>
        /// 새 런 시작 시 화물선을 쇄빙선 뒤에 배치하고 기존 경로를 모두 초기화한다.
        /// </summary>
        private void HandleRunStarted(RunStartContext context)
        {
            _path.Clear();
            RecalculateBufferedPointCount();
            _path.Enqueue(context.SpawnPosition);
            _shipPosition = context.SpawnPosition;
            _state = CargoFollowState.WaitingForPath;

            if (_rigidbody != null && _config != null)
            {
                _rigidbody.position = context.SpawnPosition + Vector2.down * _config.FollowDistance;
                _rigidbody.rotation = 0f;
                _rigidbody.linearVelocity = Vector2.zero;
                _rigidbody.angularVelocity = 0f;
            }
        }

        /// <summary>
        /// 귀환 확정 시 화물선을 기지 출항 위치 뒤쪽으로 즉시 이동시키고 추종 경로를 초기화한다.
        /// </summary>
        private void HandleReturnTeleportRequested(Vector2 basePosition)
        {
            _path.Clear();
            _shipPosition = basePosition;
            _state = CargoFollowState.WaitingForPath;

            if (_rigidbody == null)
            {
                return;
            }

            float followDistance = _config != null ? _config.FollowDistance : 2f;
            _rigidbody.position = basePosition + Vector2.down * followDistance;
            _rigidbody.rotation = 0f;
            _rigidbody.linearVelocity = Vector2.zero;
            _rigidbody.angularVelocity = 0f;
        }

        /// <summary>
        /// 탐험 외 상태에서는 화물선 이동을 정지한다.
        /// </summary>
        private void HandleRunStateChanged(RunState state)
        {
            _runState = state;
            if (state != RunState.Exploring && state != RunState.Returning && _rigidbody != null)
            {
                _rigidbody.linearVelocity = Vector2.zero;
                _rigidbody.angularVelocity = 0f;
            }
        }

        /// <summary>
        /// 지나치게 멀어진 경우 아직 소비하지 않은 개척 경로의 가장 오래된 안전 점으로 복구한다.
        /// </summary>
        private void RecoverToPath()
        {
            _state = CargoFollowState.Recovering;
            Vector2 safePoint = _path.Peek();
            _rigidbody.position = safePoint;
            _rigidbody.linearVelocity = Vector2.zero;
            _rigidbody.angularVelocity = 0f;
            GameplayEvents.RaisePocMessage("화물선이 개척 경로로 자동 복구되었습니다.");
        }

        /// <summary>
        /// 목표 후방 거리를 경로 샘플 개수로 환산한다.
        /// </summary>
        private void RecalculateBufferedPointCount()
        {
            if (_config == null)
            {
                _minimumBufferedPoints = 1;
                return;
            }

            _minimumBufferedPoints = Mathf.Max(1, Mathf.CeilToInt(_config.FollowDistance / Mathf.Max(_config.PathSampleDistance, Mathf.Epsilon)));
        }
    }
}
