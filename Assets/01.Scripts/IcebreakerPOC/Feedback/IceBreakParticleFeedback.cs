using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 쇄빙 접촉 이벤트를 하나의 재사용 IceBreakParticle 인스턴스로 표현해 연속 쇄빙 중 Instantiate/Destroy를 반복하지 않는다.
    /// </summary>
    public sealed class IceBreakParticleFeedback : MonoBehaviour
    {
        private const int PARTICLE_SORTING_ORDER = 40;

        [SerializeField, Tooltip("쇄빙 접촉 위치에서 재생할 IceBreakParticle 프리팹입니다.")]
        private GameObject _particlePrefab;

        [SerializeField, Min(0.02f), Tooltip("마지막 쇄빙 접촉 이후 파티클 방출을 멈출 때까지의 대기 시간입니다.")]
        private float _stopDelay = 0.14f;

        [SerializeField, Min(0.01f), Tooltip("필드 쇄빙 파티클의 전체 표시 크기 배율입니다.")]
        private float _visualScale = 0.7f;

        private GameObject _instance;
        private ParticleSystem[] _particleSystems;
        private Quaternion _prefabBaseRotation = Quaternion.identity;
        private float _lastRequestTime;
        private bool _emitting;

        /// <summary>
        /// 쇄빙 파티클 요청 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.IceBreakParticleRequested += HandleParticleRequested;
        }

        /// <summary>
        /// 비활성화 시 이벤트 구독과 진행 중 방출을 정리한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.IceBreakParticleRequested -= HandleParticleRequested;
            StopEmission();
        }

        /// <summary>
        /// 런타임에 생성한 파티클 인스턴스를 컴포넌트 파괴 시 함께 제거한다.
        /// </summary>
        private void OnDestroy()
        {
            if (_instance != null)
            {
                Destroy(_instance);
            }
        }

        /// <summary>
        /// 쇄빙 접촉이 잠시 끊기면 기존 파티클은 남은 수명만 재생하고 새 방출만 중단한다.
        /// </summary>
        private void Update()
        {
            if (_emitting && Time.time - _lastRequestTime >= _stopDelay)
            {
                StopEmission();
            }
        }

        /// <summary>
        /// 최신 접촉점/법선 방향으로 재사용 파티클을 이동·회전하고 연속 방출 상태를 유지한다.
        /// </summary>
        private void HandleParticleRequested(IceBreakParticleRequest request)
        {
            if (_particlePrefab == null || request.Intensity <= 0f)
            {
                return;
            }

            EnsureInstance();
            if (_instance == null || _particleSystems == null)
            {
                return;
            }

            _instance.transform.position = new Vector3(request.WorldPosition.x, request.WorldPosition.y, -0.1f);
            float angle = Mathf.Atan2(request.SurfaceNormal.y, request.SurfaceNormal.x) * Mathf.Rad2Deg;
            _instance.transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward) * _prefabBaseRotation;
            float intensityScale = Mathf.Lerp(0.8f, 1.15f, Mathf.Clamp01(request.Intensity));
            _instance.transform.localScale = Vector3.one * (_visualScale * intensityScale);

            for (int i = 0; i < _particleSystems.Length; i++)
            {
                ParticleSystem system = _particleSystems[i];
                if (system != null)
                {
                    system.Play(true);
                }
            }

            _lastRequestTime = Time.time;
            _emitting = true;
        }

        /// <summary>
        /// 프리팹을 최초 요청 시 한 번만 생성하고 ParticleSystem 배열과 원본 회전을 캐싱한다.
        /// </summary>
        private void EnsureInstance()
        {
            if (_instance != null)
            {
                return;
            }

            _instance = Instantiate(_particlePrefab);
            _instance.name = "IceBreakParticle_Runtime";
            _prefabBaseRotation = _instance.transform.rotation;
            _particleSystems = _instance.GetComponentsInChildren<ParticleSystem>(true);
            PocParticleVisualUtility.PrepareParticleHierarchy(_instance, PARTICLE_SORTING_ORDER);
            for (int i = 0; i < _particleSystems.Length; i++)
            {
                ParticleSystem system = _particleSystems[i];
                if (system != null)
                {
                    system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }

            _emitting = false;
        }

        /// <summary>
        /// 현재 파티클의 기존 입자는 유지하면서 새 입자 방출만 중단한다.
        /// </summary>
        private void StopEmission()
        {
            if (_particleSystems != null)
            {
                for (int i = 0; i < _particleSystems.Length; i++)
                {
                    ParticleSystem system = _particleSystems[i];
                    if (system != null)
                    {
                        system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    }
                }
            }

            _emitting = false;
        }
    }
}
