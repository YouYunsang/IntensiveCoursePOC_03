using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 특수 발견물 Sprite 위를 얼음 Sprite 셀로 덮고 해동 진행도만큼 실제 얼음 조각을 지우며 마우스 작업 입력/FireParticle을 표현하는 View다.
    /// </summary>
    [RequireComponent(typeof(RectTransform), typeof(Image))]
    public sealed class ProcessingGridView : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IPointerMoveHandler, IPointerExitHandler
    {
        private const int FIRE_PARTICLE_SORTING_ORDER = 32000;
        private const float PARTICLE_Z_OFFSET = -0.08f;

        [SerializeField, Tooltip("같은 GameObject의 RectTransform입니다. Reset에서 자동 연결됩니다.")]
        private RectTransform _rectTransform;

        [SerializeField, Tooltip("같은 GameObject의 작업 영역 배경 Image입니다. Reset에서 자동 연결됩니다.")]
        private Image _background;

        [SerializeField, Tooltip("해동 중 특수 발견물 위를 덮는 얼음 조각에 사용할 Sprite입니다. 비어 있으면 POC 사각 Sprite를 사용합니다.")]
        private Sprite _iceSprite;

        [SerializeField, Tooltip("해동 브러시가 눌려 있는 동안 포인터 위치에서 재생할 FireParticle 프리팹입니다.")]
        private GameObject _fireParticlePrefab;

        [SerializeField, Min(0.01f), Tooltip("UI 작업 영역에서 FireParticle의 표시 크기 배율입니다.")]
        private float _fireParticleScale = 0.16f;

        // 작업 셀 Image를 세션 간 재사용해 Instantiate/GC를 줄인다.
        private readonly List<Image> _cells = new();
        // 얼음 아래에서 드러날 특수 발견물 Sprite Image다.
        private Image _subjectImage;
        // 해동 중 하나만 재사용하는 FireParticle 인스턴스다.
        private GameObject _fireParticleInstance;
        // FireParticle 하위 ParticleSystem을 최초 생성 시 캐싱한다.
        private ParticleSystem[] _fireParticleSystems;
        // 프리팹이 가진 원본 회전을 보존한다.
        private Quaternion _fireParticleBaseRotation = Quaternion.identity;
        // 현재 세션의 셀 가로 개수다.
        private int _columns;
        // 현재 세션의 셀 세로 개수다.
        private int _rows;
        // 같은 특수 화물의 프레임별 상태 갱신과 새로운 작업 세션을 구분하기 위한 인스턴스 ID다.
        private string _sessionId = string.Empty;
        // 현재 세션 작업 종류다.
        private BaseProcessingMode _mode;
        // 현재 마우스가 눌린 상태인지 저장한다.
        private bool _pressed;
        // 해동 셀 기본 얼음 색상이다.
        private readonly Color _iceColor = new(0.58f, 0.9f, 1f, 0.96f);
        // 완전 손상 부위를 구분할 색상이다.
        private readonly Color _damageColor = new(0.85f, 0.18f, 0.12f, 0.72f);

        /// <summary>
        /// 같은 GameObject의 RectTransform과 Image를 Inspector에서 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _rectTransform = GetComponent<RectTransform>();
            _background = GetComponent<Image>();
        }

        /// <summary>
        /// 자기 컴포넌트 참조를 보완하고 작업 세션/셀 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            _rectTransform ??= GetComponent<RectTransform>();
            _background ??= GetComponent<Image>();
            EnsureSubjectImage();
            PocUiEvents.ProcessingSessionChanged += HandleSessionChanged;
            PocUiEvents.ProcessingCellChanged += HandleCellChanged;
            PocUiEvents.RequestRefresh();
        }

        /// <summary>
        /// 비활성화 시 입력/FireParticle 상태와 UI 이벤트 구독을 정리한다.
        /// </summary>
        private void OnDisable()
        {
            _pressed = false;
            StopFireParticle();
            PocUiEvents.RaiseProcessingPointerChanged(Vector2.zero, false);
            PocUiEvents.ProcessingSessionChanged -= HandleSessionChanged;
            PocUiEvents.ProcessingCellChanged -= HandleCellChanged;
        }

        /// <summary>
        /// 런타임에 생성한 FireParticle 인스턴스를 View 파괴 시 함께 제거한다.
        /// </summary>
        private void OnDestroy()
        {
            if (_fireParticleInstance != null)
            {
                Destroy(_fireParticleInstance);
            }
        }

        /// <summary>
        /// 마우스를 누르면 현재 위치를 작업 시작 입력으로 전달하고 해동 중이면 FireParticle 방출을 시작한다.
        /// </summary>
        public void OnPointerDown(PointerEventData eventData)
        {
            _pressed = true;
            PublishPointer(eventData);
        }

        /// <summary>
        /// 마우스를 떼면 작업 입력과 FireParticle 방출을 중단한다.
        /// </summary>
        public void OnPointerUp(PointerEventData eventData)
        {
            _pressed = false;
            PublishPointer(eventData);
            StopFireParticle();
        }

        /// <summary>
        /// 눌린 상태로 드래그하면 최신 작업 위치와 FireParticle 위치를 전달한다.
        /// </summary>
        public void OnDrag(PointerEventData eventData)
        {
            PublishPointer(eventData);
        }

        /// <summary>
        /// 눌린 상태에서 포인터가 움직일 때도 최신 작업 위치와 FireParticle 위치를 전달한다.
        /// </summary>
        public void OnPointerMove(PointerEventData eventData)
        {
            if (_pressed)
            {
                PublishPointer(eventData);
            }
        }

        /// <summary>
        /// 작업 영역을 벗어나면 눌림과 FireParticle 방출을 해제해 화면 밖에서 계속 작업되는 문제를 막는다.
        /// </summary>
        public void OnPointerExit(PointerEventData eventData)
        {
            _pressed = false;
            StopFireParticle();
            PocUiEvents.RaiseProcessingPointerChanged(Vector2.zero, false);
        }

        /// <summary>
        /// 새 작업 세션의 발견물 Sprite/그리드/모드를 반영하고 얼음층을 발견물 위에 다시 배치한다.
        /// </summary>
        private void HandleSessionChanged(ProcessingSessionPresentation presentation)
        {
            if (!presentation.Visible || presentation.Columns <= 0 || presentation.Rows <= 0)
            {
                _sessionId = string.Empty;
                _columns = 0;
                _rows = 0;
                _mode = BaseProcessingMode.None;
                _pressed = false;
                StopFireParticle();
                SetActiveCellCount(0);
                SetSubjectVisible(false);
                return;
            }

            bool requiresGridReset =
                !string.Equals(_sessionId, presentation.SessionId, System.StringComparison.Ordinal) ||
                _mode != presentation.Mode ||
                _columns != presentation.Columns ||
                _rows != presentation.Rows;

            _sessionId = presentation.SessionId;
            _mode = presentation.Mode;
            _columns = presentation.Columns;
            _rows = presentation.Rows;

            EnsureSubjectImage();
            ApplySubjectPresentation(presentation);

            int count = _columns * _rows;
            EnsureCellCount(count);
            if (requiresGridReset)
            {
                LayoutCells(count);
                SetActiveCellCount(count);
            }

            if (_background != null)
            {
                _background.color = Color.Lerp(new Color(0.025f, 0.045f, 0.06f, 1f), presentation.SubjectColor, 0.16f);
            }

            if (_mode != BaseProcessingMode.Thawing)
            {
                StopFireParticle();
            }
        }

        /// <summary>
        /// 변경된 셀 하나만 갱신해 해동 진행만큼 얼음 Sprite가 실제로 투명해지고 그 뒤 발견물이 드러나게 한다.
        /// </summary>
        private void HandleCellChanged(ProcessingCellPresentation presentation)
        {
            if (presentation.Index < 0 || presentation.Index >= _cells.Count || !_cells[presentation.Index].gameObject.activeSelf)
            {
                return;
            }

            Image cell = _cells[presentation.Index];
            if (_mode == BaseProcessingMode.Thawing)
            {
                float iceAlpha = 1f - presentation.Progress;
                if (presentation.Damage > 0f)
                {
                    cell.enabled = true;
                    Color damaged = Color.Lerp(new Color(0.35f, 0.04f, 0.02f, 0.1f), _damageColor, presentation.Damage);
                    cell.color = new Color(damaged.r, damaged.g, damaged.b, Mathf.Max(0.12f, presentation.Damage * 0.62f));
                }
                else
                {
                    bool isMelted = presentation.Progress >= 1f - 0.001f;
                    cell.enabled = !isMelted;
                    Color baseColor = GetIceCellColor(presentation.Index);
                    Color meltingColor = Color.Lerp(baseColor, new Color(0.86f, 1f, 1f, baseColor.a), presentation.Progress);
                    float visualAlpha = Mathf.Lerp(baseColor.a, 0.06f, presentation.Progress);
                    cell.color = new Color(meltingColor.r, meltingColor.g, meltingColor.b, visualAlpha);
                }
            }
            else if (_mode == BaseProcessingMode.Drilling)
            {
                if (presentation.Damage >= 1f - Mathf.Epsilon)
                {
                    cell.enabled = true;
                    cell.color = _damageColor;
                }
                else
                {
                    float remaining = 1f - presentation.Progress;
                    cell.enabled = remaining > 0.001f;
                    cell.color = new Color(0.9f, 0.76f, 0.38f, Mathf.Lerp(0.05f, 0.78f, remaining));
                }
            }
        }

        /// <summary>
        /// 포인터 화면 좌표를 작업 Rect 기준 0~1 좌표로 변환해 ViewModel에 전달하고 해동 FireParticle을 해당 위치로 이동한다.
        /// </summary>
        private void PublishPointer(PointerEventData eventData)
        {
            if (_rectTransform == null || _columns <= 0 || _rows <= 0 || eventData == null)
            {
                return;
            }

            Camera eventCamera = eventData.pressEventCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_rectTransform, eventData.position, eventCamera, out Vector2 local))
            {
                return;
            }

            Rect rect = _rectTransform.rect;
            Vector2 normalized = new(
                Mathf.InverseLerp(rect.xMin, rect.xMax, local.x),
                Mathf.InverseLerp(rect.yMin, rect.yMax, local.y));
            PocUiEvents.RaiseProcessingPointerChanged(normalized, _pressed);

            if (_mode == BaseProcessingMode.Thawing && _pressed)
            {
                UpdateFireParticle(local);
            }
        }

        /// <summary>
        /// 얼음 아래에 배치할 발견물 Image를 최초 한 번 생성하고 항상 셀보다 뒤쪽 Sibling으로 유지한다.
        /// </summary>
        private void EnsureSubjectImage()
        {
            if (_subjectImage != null)
            {
                return;
            }

            GameObject subjectObject = new("RevealedSubject", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform rect = subjectObject.GetComponent<RectTransform>();
            rect.SetParent(transform, false);
            rect.anchorMin = new Vector2(0.08f, 0.08f);
            rect.anchorMax = new Vector2(0.92f, 0.92f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            _subjectImage = subjectObject.GetComponent<Image>();
            _subjectImage.raycastTarget = false;
            _subjectImage.preserveAspect = true;
            rect.SetAsFirstSibling();
        }

        /// <summary>
        /// 현재 특수 발견물의 Sprite와 색상을 얼음 뒤 Image에 적용한다.
        /// </summary>
        private void ApplySubjectPresentation(ProcessingSessionPresentation presentation)
        {
            if (_subjectImage == null)
            {
                return;
            }

            _subjectImage.gameObject.SetActive(true);
            _subjectImage.sprite = presentation.SubjectSprite != null ? presentation.SubjectSprite : PocRuntimeSpriteLibrary.Circle;
            _subjectImage.color = new Color(presentation.SubjectColor.r, presentation.SubjectColor.g, presentation.SubjectColor.b, 1f);
            _subjectImage.rectTransform.SetAsFirstSibling();
        }

        /// <summary>
        /// 특수 발견물 Image의 표시 여부를 변경한다.
        /// </summary>
        private void SetSubjectVisible(bool visible)
        {
            if (_subjectImage != null)
            {
                _subjectImage.gameObject.SetActive(visible);
            }
        }

        /// <summary>
        /// 요청된 최대 셀 수까지 Ice Image를 한 번 생성하고 이후 세션에서 재사용한다.
        /// </summary>
        private void EnsureCellCount(int count)
        {
            while (_cells.Count < count)
            {
                GameObject cellObject = new($"IceFragment_{_cells.Count}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                RectTransform rect = cellObject.GetComponent<RectTransform>();
                rect.SetParent(transform, false);
                Image image = cellObject.GetComponent<Image>();
                image.raycastTarget = false;
                image.sprite = _iceSprite != null ? _iceSprite : PocRuntimeSpriteLibrary.Square;
                image.type = Image.Type.Simple;
                image.preserveAspect = false;
                _cells.Add(image);
            }
        }

        /// <summary>
        /// 현재 그리드 행/열에 맞춰 모든 활성 셀을 배치하고 해동 모드에서는 불투명 얼음 Sprite층으로 초기화한다.
        /// </summary>
        private void LayoutCells(int count)
        {
            Sprite iceSprite = _iceSprite != null ? _iceSprite : PocRuntimeSpriteLibrary.Square;
            for (int i = 0; i < count; i++)
            {
                int x = i % _columns;
                int y = i / _columns;
                RectTransform rect = _cells[i].rectTransform;
                rect.anchorMin = new Vector2((float)x / _columns, (float)y / _rows);
                rect.anchorMax = new Vector2((float)(x + 1) / _columns, (float)(y + 1) / _rows);
                rect.offsetMin = new Vector2(-0.5f, -0.5f);
                rect.offsetMax = new Vector2(0.5f, 0.5f);
                Image cell = _cells[i];
                cell.enabled = true;
                cell.sprite = iceSprite;
                cell.color = _mode == BaseProcessingMode.Thawing ? GetIceCellColor(i) : new Color(0.9f, 0.76f, 0.38f, 0.78f);
            }
        }

        /// <summary>
        /// 셀별로 미세한 밝기 차이를 줘 단색 격자보다 여러 얼음 조각이 겹친 것처럼 보이게 한다.
        /// </summary>
        private Color GetIceCellColor(int index)
        {
            float variation = 0.94f + (Mathf.Abs(Mathf.Sin(index * 12.9898f)) * 0.06f);
            return new Color(
                Mathf.Clamp01(_iceColor.r * variation),
                Mathf.Clamp01(_iceColor.g * variation),
                Mathf.Clamp01(_iceColor.b * variation),
                _iceColor.a);
        }

        /// <summary>
        /// 지정 개수만 작업 셀을 활성화하고 나머지 재사용 셀은 숨긴다.
        /// </summary>
        private void SetActiveCellCount(int count)
        {
            for (int i = 0; i < _cells.Count; i++)
            {
                _cells[i].gameObject.SetActive(i < count);
            }
        }

        /// <summary>
        /// FireParticle 프리팹을 최초 해동 입력에서 한 번만 생성하고 파티클/Material/정렬 상태를 캐싱한다.
        /// </summary>
        private void EnsureFireParticle()
        {
            if (_fireParticleInstance != null || _fireParticlePrefab == null)
            {
                return;
            }

            _fireParticleInstance = Instantiate(_fireParticlePrefab);
            _fireParticleInstance.name = "FireParticle_Runtime";
            _fireParticleBaseRotation = _fireParticleInstance.transform.rotation;
            _fireParticleInstance.transform.localScale = Vector3.one * _fireParticleScale;
            _fireParticleSystems = _fireParticleInstance.GetComponentsInChildren<ParticleSystem>(true);
            PocParticleVisualUtility.PrepareParticleHierarchy(_fireParticleInstance, FIRE_PARTICLE_SORTING_ORDER);

            if (_fireParticleSystems != null)
            {
                for (int i = 0; i < _fireParticleSystems.Length; i++)
                {
                    ParticleSystem system = _fireParticleSystems[i];
                    if (system == null)
                    {
                        continue;
                    }

                    ParticleSystem.MainModule main = system.main;
                    main.simulationSpace = ParticleSystemSimulationSpace.World;
                }
            }

            if (_fireParticleSystems != null)
            {
                for (int i = 0; i < _fireParticleSystems.Length; i++)
                {
                    ParticleSystem system = _fireParticleSystems[i];
                    if (system != null)
                    {
                        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    }
                }
            }
        }

        /// <summary>
        /// 작업 Rect의 로컬 포인터를 ScreenSpaceCamera Canvas 월드 위치로 변환해 FireParticle을 이동하고 방출을 유지한다.
        /// </summary>
        private void UpdateFireParticle(Vector2 localPosition)
        {
            EnsureFireParticle();
            if (_fireParticleInstance == null || _fireParticleSystems == null)
            {
                return;
            }

            Vector3 worldPosition = _rectTransform.TransformPoint(localPosition);
            worldPosition.z += PARTICLE_Z_OFFSET;
            _fireParticleInstance.transform.position = worldPosition;
            _fireParticleInstance.transform.rotation = _fireParticleBaseRotation;
            _fireParticleInstance.transform.localScale = Vector3.one * _fireParticleScale;

            for (int i = 0; i < _fireParticleSystems.Length; i++)
            {
                ParticleSystem system = _fireParticleSystems[i];
                if (system != null)
                {
                    system.Play(true);
                }
            }
        }

        /// <summary>
        /// FireParticle의 기존 입자는 자연스럽게 사라지게 두고 추가 방출만 중단한다.
        /// </summary>
        private void StopFireParticle()
        {
            if (_fireParticleSystems == null)
            {
                return;
            }

            for (int i = 0; i < _fireParticleSystems.Length; i++)
            {
                ParticleSystem system = _fireParticleSystems[i];
                if (system != null)
                {
                    system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }
        }
    }
}
