using UnityEngine;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 고정 화물 슬롯 배경을 데이터가 있는 슬롯에서만 보이게 해 스크롤 목록 가독성을 유지한다.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public sealed class CargoItemSlotBackgroundView : MonoBehaviour
    {
        [SerializeField, Min(0), Tooltip("화물 목록 프레젠테이션에서 표시할 0 기반 슬롯 인덱스입니다.")]
        private int _slotIndex;

        [SerializeField, Tooltip("데이터가 있는 슬롯에 사용할 배경색입니다.")]
        private Color _visibleColor = new(0.04f, 0.075f, 0.095f, 0.96f);

        [SerializeField, Tooltip("같은 GameObject의 Image입니다. Reset에서 자동 연결됩니다.")]
        private Image _image;

        /// <summary>
        /// Inspector에서 같은 GameObject의 Image를 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _image = GetComponent<Image>();
        }

        /// <summary>
        /// 화물 목록 표시 변경을 구독한다.
        /// </summary>
        private void OnEnable()
        {
            _image ??= GetComponent<Image>();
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
        /// 화물 데이터가 있는 슬롯만 배경을 표시한다.
        /// </summary>
        private void HandlePresentation(CargoInventoryPresentation presentation)
        {
            if (_image == null)
            {
                return;
            }

            bool hasItem = presentation.Items != null && _slotIndex >= 0 && _slotIndex < presentation.Items.Count;
            _image.color = hasItem ? _visibleColor : Color.clear;
        }
    }
}
