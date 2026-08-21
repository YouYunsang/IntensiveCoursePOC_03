using UnityEngine;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 고정 화물 슬롯의 Sprite 아이콘을 표시하고 클릭 시 해당 화물의 버리기 메뉴를 요청한다.
    /// </summary>
    [RequireComponent(typeof(Image), typeof(Button))]
    public sealed class CargoItemSlotIconView : MonoBehaviour
    {
        [SerializeField, Min(0), Tooltip("화물 목록 프레젠테이션에서 표시할 0 기반 슬롯 인덱스입니다.")]
        private int _slotIndex;

        [SerializeField, Tooltip("같은 GameObject의 Image입니다. Reset에서 자동 연결됩니다.")]
        private Image _image;

        [SerializeField, Tooltip("같은 GameObject의 Button입니다. Reset에서 자동 연결됩니다.")]
        private Button _button;

        // 현재 슬롯에 표시 중인 화물 ID다.
        private string _itemId;
        // 현재 슬롯에 유효한 화물이 존재하는지 나타낸다.
        private bool _hasItem;

        /// <summary>
        /// Inspector에서 같은 GameObject의 Image와 Button을 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _image = GetComponent<Image>();
            _button = GetComponent<Button>();
        }

        /// <summary>
        /// 화물 목록 표시 변경과 아이콘 클릭을 구독한다.
        /// </summary>
        private void OnEnable()
        {
            _image ??= GetComponent<Image>();
            _button ??= GetComponent<Button>();
            if (_button != null)
            {
                _button.transition = Selectable.Transition.None;
                _button.onClick.AddListener(HandleClicked);
            }
            PocUiEvents.CargoInventoryChanged += HandlePresentation;
            PocUiEvents.RequestRefresh();
        }

        /// <summary>
        /// 비활성화 시 등록한 콜백을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            _button?.onClick.RemoveListener(HandleClicked);
            PocUiEvents.CargoInventoryChanged -= HandlePresentation;
        }

        /// <summary>
        /// 지정 슬롯의 아이콘/색상/클릭 가능 상태를 현재 화물 데이터에 맞춰 갱신한다.
        /// </summary>
        private void HandlePresentation(CargoInventoryPresentation presentation)
        {
            _hasItem = presentation.Items != null && _slotIndex >= 0 && _slotIndex < presentation.Items.Count;
            if (_hasItem)
            {
                CargoItemPresentation item = presentation.Items[_slotIndex];
                _itemId = item.Id;
                if (_image != null)
                {
                    bool hasIcon = item.Icon != null;
                    _image.sprite = hasIcon ? item.Icon : PocRuntimeSpriteLibrary.Circle;
                    _image.color = item.IconColor;
                }
            }
            else
            {
                _itemId = null;
                if (_image != null)
                {
                    _image.sprite = PocRuntimeSpriteLibrary.Circle;
                    _image.color = Color.clear;
                }
            }

            if (_image != null)
            {
                _image.raycastTarget = presentation.Visible && _hasItem;
            }

            if (_button != null)
            {
                _button.interactable = presentation.Visible && _hasItem;
            }
        }

        /// <summary>
        /// 아이콘 클릭을 선택 화물 ID가 포함된 버리기 메뉴 요청으로 변환한다.
        /// </summary>
        private void HandleClicked()
        {
            if (_hasItem && !string.IsNullOrWhiteSpace(_itemId))
            {
                PocUiEvents.RequestCargoDropMenu(_itemId);
            }
        }
    }
}
