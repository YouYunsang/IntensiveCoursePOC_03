using System.Collections.Generic;
using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 쇄빙선 현재 위치를 중심으로 일정 반경의 자원/거대 자원/전리품만 감지한다.
    /// </summary>
    public sealed class RadarSensor : MonoBehaviour
    {
        [SerializeField, Tooltip("근거리 레이더 탐지 설정입니다.")]
        private RadarConfig _config;

        [SerializeField, Tooltip("RadarTarget이 존재하는 Collider 레이어를 제한합니다. POC 기본값은 Everything입니다.")]
        private LayerMask _targetLayers = ~0;

        private Collider2D[] _colliderBuffer;
        private ContactFilter2D _contactFilter;
        private readonly List<RadarDetection> _detections = new();
        private readonly HashSet<int> _seenTargets = new();
        private float _nextScanTime;
        private RunState _runState = RunState.AtBase;

        /// <summary>
        /// 설정된 최대 감지 수만큼 재사용 Collider 버퍼를 한 번만 생성한다.
        /// </summary>
        private void Awake()
        {
            int capacity = _config != null ? Mathf.Max(1, _config.MaxTargets) : 1;
            _colliderBuffer = new Collider2D[capacity];
            _contactFilter = new ContactFilter2D();
            _contactFilter.SetLayerMask(_targetLayers);
            _contactFilter.useTriggers = true;
        }

        /// <summary>
        /// 런 상태 변경 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.RunStateChanged += HandleRunStateChanged;
        }

        /// <summary>
        /// 비활성화 시 런 상태 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.RunStateChanged -= HandleRunStateChanged;
        }

        /// <summary>
        /// 설정된 주기마다 근거리 레이더를 다시 스캔한다.
        /// </summary>
        private void Update()
        {
            if (_runState != RunState.Exploring || _config == null || Time.time < _nextScanTime)
            {
                return;
            }

            _nextScanTime = Time.time + _config.ScanInterval;
            Scan();
        }

        /// <summary>
        /// 물리 버퍼에서 RadarTarget만 추출하고 일반 자원은 방향만, 특수 대상은 상대 위치를 정확히 계산한다.
        /// </summary>
        private void Scan()
        {
            _detections.Clear();
            _seenTargets.Clear();

            int hitCount = Physics2D.OverlapCircle(transform.position, _config.ScanRadius, _contactFilter, _colliderBuffer);
            for (int i = 0; i < hitCount; i++)
            {
                Collider2D hit = _colliderBuffer[i];
                if (hit == null)
                {
                    continue;
                }

                RadarTarget target = hit.GetComponent<RadarTarget>();
                if (target == null)
                {
                    continue;
                }

                int instanceId = target.GetInstanceID();
                if (!_seenTargets.Add(instanceId))
                {
                    continue;
                }

                Vector2 relative = (Vector2)target.transform.position - (Vector2)transform.position;
                Vector2 normalized = target.Precision == RadarTargetPrecision.ApproximateDirection
                    ? relative.normalized * _config.ApproximateDirectionRadius
                    : Vector2.ClampMagnitude(relative / Mathf.Max(_config.ScanRadius, Mathf.Epsilon), 1f);

                _detections.Add(new RadarDetection(normalized, target.Category, target.Precision));
            }

            GameplayEvents.RaiseRadarScanUpdated(_detections);
        }

        /// <summary>
        /// 탐험 외 상태에서는 레이더 표시를 즉시 비운다.
        /// </summary>
        private void HandleRunStateChanged(RunState state)
        {
            _runState = state;
            if (state != RunState.Exploring)
            {
                _detections.Clear();
                GameplayEvents.RaiseRadarScanUpdated(_detections);
            }
        }
    }
}
