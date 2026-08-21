using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 런 화물 종류 수에 맞춰 ScrollRect Content 높이만 조절해 빈 스크롤 영역을 줄인다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class CargoScrollContentView : MonoBehaviour
    {
        [SerializeField, Min(1f), Tooltip("화물 슬롯 한 칸이 차지하는 세로 간격입니다.")]
        private float _slotHeight = 70f;

        [SerializeField, Min(1f), Tooltip("목록이 비어 있어도 유지할 최소 Content 높이입니다.")]
        private float _minimumHeight = 310f;

        [SerializeField, Tooltip("같은 GameObject의 RectTransform입니다. Reset에서 자동 연결됩니다.")]
        private RectTransform _rectTransform;

        /// <summary>
        /// Inspector에서 같은 GameObject의 RectTransform을 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _rectTransform = GetComponent<RectTransform>();
        }

        /// <summary>
        /// 화물 목록 변경을 구독한다.
        /// </summary>
        private void OnEnable()
        {
            _rectTransform ??= GetComponent<RectTransform>();
            PocUiEvents.CargoInventoryChanged += HandlePresentation;
            PocUiEvents.RequestRefresh();
        }

        /// <summary>
        /// 비활성화 시 화물 목록 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            PocUiEvents.CargoInventoryChanged -= HandlePresentation;
        }

        /// <summary>
        /// 현재 화물 종류 수에 맞춰 Content 세로 크기를 갱신한다.
        /// </summary>
        private void HandlePresentation(CargoInventoryPresentation presentation)
        {
            if (_rectTransform == null)
            {
                return;
            }

            int count = presentation.Items?.Count ?? 0;
            Vector2 size = _rectTransform.sizeDelta;
            size.y = Mathf.Max(_minimumHeight, count * _slotHeight);
            _rectTransform.sizeDelta = size;
        }
    }
}
