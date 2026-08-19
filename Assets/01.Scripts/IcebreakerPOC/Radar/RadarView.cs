using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// RadarViewModel의 프레젠테이션 데이터만 받아 플레이어 중심 근거리 레이더 점을 그리는 View다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class RadarView : MonoBehaviour
    {
        [SerializeField, Tooltip("같은 GameObject의 RadarViewModel입니다. Reset에서 자동 연결됩니다.")]
        private RadarViewModel _viewModel;

        [SerializeField, Min(1f), Tooltip("레이더 점 한 개의 UI 크기입니다.")]
        private float _blipSize = 10f;

        [SerializeField, Tooltip("일반 자원 신호 색상입니다.")]
        private Color _resourceColor = Color.yellow;

        [SerializeField, Tooltip("거대 자원 신호 색상입니다.")]
        private Color _giantResourceColor = Color.magenta;

        [SerializeField, Tooltip("전리품 신호 색상입니다.")]
        private Color _trophyColor = Color.cyan;

        // 생성된 레이더 점 Image를 재사용해 매 스캔 GC/Instantiate를 줄인다.
        private readonly List<Image> _blips = new();
        // 같은 GameObject의 RectTransform을 레이더 점 배치 기준으로 사용한다.
        private RectTransform _rectTransform;

        /// <summary>
        /// Inspector에서 같은 GameObject의 ViewModel을 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _viewModel = GetComponent<RadarViewModel>();
            _rectTransform = GetComponent<RectTransform>();
        }

        /// <summary>
        /// ViewModel과 RectTransform이 누락된 경우 같은 GameObject에서만 보완한다.
        /// </summary>
        private void Awake()
        {
            _viewModel ??= GetComponent<RadarViewModel>();
            _rectTransform ??= GetComponent<RectTransform>();
        }

        /// <summary>
        /// ViewModel 변경 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            if (_viewModel != null)
            {
                _viewModel.Changed += Refresh;
            }
        }

        /// <summary>
        /// 비활성화 시 ViewModel 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            if (_viewModel != null)
            {
                _viewModel.Changed -= Refresh;
            }
        }

        /// <summary>
        /// 필요한 만큼 UI 점을 재사용/확장하고 정규화 상대 좌표를 레이더 영역에 배치한다.
        /// </summary>
        private void Refresh()
        {
            if (_viewModel == null || _rectTransform == null)
            {
                return;
            }

            IReadOnlyList<RadarDetection> detections = _viewModel.Detections;
            EnsureBlipCount(detections.Count);

            Vector2 halfSize = _rectTransform.rect.size * 0.5f;
            float radius = Mathf.Max(0f, Mathf.Min(halfSize.x, halfSize.y) - _blipSize);
            for (int i = 0; i < _blips.Count; i++)
            {
                bool active = i < detections.Count;
                _blips[i].gameObject.SetActive(active);
                if (!active)
                {
                    continue;
                }

                RadarDetection detection = detections[i];
                RectTransform rect = _blips[i].rectTransform;
                rect.anchoredPosition = detection.NormalizedRelativePosition * radius;
                _blips[i].color = GetCategoryColor(detection.Category);
            }
        }

        /// <summary>
        /// 레이더 감지 수만큼 Image 점을 한 번 생성한 뒤 계속 재사용한다.
        /// </summary>
        private void EnsureBlipCount(int requiredCount)
        {
            while (_blips.Count < requiredCount)
            {
                GameObject blipObject = new("RadarBlip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                RectTransform rect = blipObject.GetComponent<RectTransform>();
                rect.SetParent(transform, false);
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = Vector2.one * _blipSize;

                Image image = blipObject.GetComponent<Image>();
                image.raycastTarget = false;
                _blips.Add(image);
            }
        }

        /// <summary>
        /// 레이더 대상 종류에 맞는 UI 색상을 반환한다.
        /// </summary>
        private Color GetCategoryColor(RadarTargetCategory category)
        {
            return category switch
            {
                RadarTargetCategory.GiantResource => _giantResourceColor,
                RadarTargetCategory.Trophy => _trophyColor,
                _ => _resourceColor
            };
        }
    }
}
