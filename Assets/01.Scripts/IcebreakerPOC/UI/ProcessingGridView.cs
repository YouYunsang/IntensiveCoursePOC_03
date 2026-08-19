using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 해동/드릴 셀 시각화를 재사용하고 마우스 드래그 위치만 정규화해 ViewModel에 전달하는 작업 View다.
    /// </summary>
    [RequireComponent(typeof(RectTransform), typeof(Image))]
    public sealed class ProcessingGridView : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IPointerMoveHandler, IPointerExitHandler
    {
        [SerializeField, Tooltip("같은 GameObject의 RectTransform입니다. Reset에서 자동 연결됩니다.")]
        private RectTransform _rectTransform;

        [SerializeField, Tooltip("같은 GameObject의 작업 영역 배경 Image입니다. Reset에서 자동 연결됩니다.")]
        private Image _background;

        // 작업 셀 Image를 세션 간 재사용해 Instantiate/GC를 줄인다.
        private readonly List<Image> _cells = new();
        // 현재 세션의 셀 가로 개수다.
        private int _columns;
        // 현재 세션의 셀 세로 개수다.
        private int _rows;
        // 현재 세션 작업 종류다.
        private BaseProcessingMode _mode;
        // 현재 마우스가 눌린 상태인지 저장한다.
        private bool _pressed;
        // 해동 셀 기본 얼음 색상이다.
        private readonly Color _iceColor = new(0.55f, 0.9f, 1f, 0.88f);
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
            PocUiEvents.ProcessingSessionChanged += HandleSessionChanged;
            PocUiEvents.ProcessingCellChanged += HandleCellChanged;
            PocUiEvents.RequestRefresh();
        }

        /// <summary>
        /// 비활성화 시 입력 상태와 UI 이벤트 구독을 정리한다.
        /// </summary>
        private void OnDisable()
        {
            _pressed = false;
            PocUiEvents.RaiseProcessingPointerChanged(Vector2.zero, false);
            PocUiEvents.ProcessingSessionChanged -= HandleSessionChanged;
            PocUiEvents.ProcessingCellChanged -= HandleCellChanged;
        }

        /// <summary>
        /// 마우스를 누르면 현재 위치를 작업 시작 입력으로 전달한다.
        /// </summary>
        public void OnPointerDown(PointerEventData eventData)
        {
            _pressed = true;
            PublishPointer(eventData);
        }

        /// <summary>
        /// 마우스를 떼면 작업 입력을 중단한다.
        /// </summary>
        public void OnPointerUp(PointerEventData eventData)
        {
            _pressed = false;
            PublishPointer(eventData);
        }

        /// <summary>
        /// 눌린 상태로 드래그하면 최신 작업 위치를 전달한다.
        /// </summary>
        public void OnDrag(PointerEventData eventData)
        {
            PublishPointer(eventData);
        }

        /// <summary>
        /// 눌린 상태에서 포인터가 움직일 때도 최신 작업 위치를 전달한다.
        /// </summary>
        public void OnPointerMove(PointerEventData eventData)
        {
            if (_pressed)
            {
                PublishPointer(eventData);
            }
        }

        /// <summary>
        /// 작업 영역을 벗어나면 눌림을 해제해 화면 밖에서 계속 작업되는 문제를 막는다.
        /// </summary>
        public void OnPointerExit(PointerEventData eventData)
        {
            _pressed = false;
            PocUiEvents.RaiseProcessingPointerChanged(Vector2.zero, false);
        }

        /// <summary>
        /// 새 작업 세션의 그리드 크기/모드/내용물 색상을 반영하고 필요한 셀만 활성화한다.
        /// </summary>
        private void HandleSessionChanged(ProcessingSessionPresentation presentation)
        {
            _mode = presentation.Mode;
            if (!presentation.Visible || presentation.Columns <= 0 || presentation.Rows <= 0)
            {
                _columns = 0;
                _rows = 0;
                _pressed = false;
                SetActiveCellCount(0);
                return;
            }

            _columns = presentation.Columns;
            _rows = presentation.Rows;
            int count = _columns * _rows;
            EnsureCellCount(count);
            LayoutCells(count);
            SetActiveCellCount(count);

            if (_background != null)
            {
                _background.color = Color.Lerp(new Color(0.03f, 0.06f, 0.08f, 1f), presentation.SubjectColor, 0.55f);
            }
        }

        /// <summary>
        /// 변경된 셀 하나만 현재 작업 모드에 맞는 얼음/자원/손상 색상으로 갱신한다.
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
                    Color damaged = Color.Lerp(new Color(0.2f, 0.02f, 0.02f, 0.12f), _damageColor, presentation.Damage);
                    cell.color = new Color(damaged.r, damaged.g, damaged.b, Mathf.Max(0.15f, presentation.Damage * 0.72f));
                }
                else
                {
                    cell.color = new Color(_iceColor.r, _iceColor.g, _iceColor.b, iceAlpha * _iceColor.a);
                }
            }
            else if (_mode == BaseProcessingMode.Drilling)
            {
                if (presentation.Damage >= 1f - Mathf.Epsilon)
                {
                    cell.color = _damageColor;
                }
                else
                {
                    float remaining = 1f - presentation.Progress;
                    cell.color = new Color(0.9f, 0.76f, 0.38f, Mathf.Lerp(0.08f, 0.82f, remaining));
                }
            }
        }

        /// <summary>
        /// 포인터 화면 좌표를 현재 작업 Rect 기준 0~1 정규화 좌표로 변환해 눌림 상태와 함께 전달한다.
        /// </summary>
        private void PublishPointer(PointerEventData eventData)
        {
            if (_rectTransform == null || _columns <= 0 || _rows <= 0)
            {
                return;
            }

            Camera eventCamera = eventData != null ? eventData.pressEventCamera : null;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_rectTransform, eventData.position, eventCamera, out Vector2 local))
            {
                return;
            }

            Rect rect = _rectTransform.rect;
            Vector2 normalized = new(
                Mathf.InverseLerp(rect.xMin, rect.xMax, local.x),
                Mathf.InverseLerp(rect.yMin, rect.yMax, local.y));
            PocUiEvents.RaiseProcessingPointerChanged(normalized, _pressed);
        }

        /// <summary>
        /// 요청된 최대 셀 수까지 Image를 한 번 생성하고 이후 세션에서 재사용한다.
        /// </summary>
        private void EnsureCellCount(int count)
        {
            while (_cells.Count < count)
            {
                GameObject cellObject = new($"WorkCell_{_cells.Count}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                RectTransform rect = cellObject.GetComponent<RectTransform>();
                rect.SetParent(transform, false);
                Image image = cellObject.GetComponent<Image>();
                image.raycastTarget = false;
                _cells.Add(image);
            }
        }

        /// <summary>
        /// 현재 그리드 행/열에 맞춰 모든 활성 셀 Rect를 작업 영역에 균등 배치한다.
        /// </summary>
        private void LayoutCells(int count)
        {
            for (int i = 0; i < count; i++)
            {
                int x = i % _columns;
                int y = i / _columns;
                RectTransform rect = _cells[i].rectTransform;
                rect.anchorMin = new Vector2((float)x / _columns, (float)y / _rows);
                rect.anchorMax = new Vector2((float)(x + 1) / _columns, (float)(y + 1) / _rows);
                rect.offsetMin = Vector2.one;
                rect.offsetMax = -Vector2.one;
                _cells[i].color = _mode == BaseProcessingMode.Thawing ? _iceColor : new Color(0.9f, 0.76f, 0.38f, 0.82f);
            }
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
    }
}
