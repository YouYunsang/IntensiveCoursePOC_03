using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 런타임 디버그 카탈로그의 지정 슬롯을 클릭 가능한 개별 지급 버튼으로 연결한다.
    /// </summary>
    [RequireComponent(typeof(Button), typeof(Image))]
    public sealed class DebugGrantSlotButtonView : MonoBehaviour
    {
        [SerializeField, Tooltip("이 슬롯이 표시할 디버그 지급 카테고리입니다.")]
        private DebugGrantCategory _category;

        [SerializeField, Min(0), Tooltip("카테고리 목록에서 표시할 0 기반 슬롯 인덱스입니다.")]
        private int _slotIndex;

        [SerializeField, Tooltip("같은 GameObject의 Button입니다. Reset에서 자동 연결됩니다.")]
        private Button _button;

        [SerializeField, Tooltip("같은 GameObject의 버튼 배경 Image입니다. Reset에서 자동 연결됩니다.")]
        private Image _image;

        // 현재 슬롯이 실행할 런타임 지급 동작이다.
        private DebugResourceAction _action;
        // 현재 슬롯이 가리키는 원본 카탈로그 인덱스다.
        private int _catalogIndex = -1;
        // 현재 슬롯에 실제 지급 대상이 존재하는지 나타낸다.
        private bool _hasItem;
        // 빈 슬롯을 다시 표시할 때 복원할 버튼 원래 색상이다.
        private Color _visibleColor = Color.white;

        /// <summary>
        /// Inspector에서 같은 GameObject의 Button을 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _button = GetComponent<Button>();
            _image = GetComponent<Image>();
        }

        /// <summary>
        /// 버튼 클릭과 디버그 프레젠테이션 변경을 구독한다.
        /// </summary>
        private void OnEnable()
        {
            _button ??= GetComponent<Button>();
            _image ??= GetComponent<Image>();
            if (_image != null)
            {
                _visibleColor = _image.color;
            }

            if (_button != null)
            {
                _button.transition = Selectable.Transition.None;
                _button.onClick.AddListener(HandleClicked);
            }
            PocUiEvents.DebugResourceChanged += HandlePresentation;
            PocUiEvents.RequestRefresh();
        }

        /// <summary>
        /// 비활성화 시 등록한 콜백을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            _button?.onClick.RemoveListener(HandleClicked);
            PocUiEvents.DebugResourceChanged -= HandlePresentation;
        }

        /// <summary>
        /// 현재 슬롯에 대응하는 런타임 카탈로그 항목을 캐시하고 버튼 활성 상태를 갱신한다.
        /// </summary>
        private void HandlePresentation(DebugResourcePresentation presentation)
        {
            IReadOnlyList<DebugGrantItemPresentation> items = GetItems(presentation);
            _hasItem = items != null && _slotIndex >= 0 && _slotIndex < items.Count;
            if (_hasItem)
            {
                DebugGrantItemPresentation item = items[_slotIndex];
                _action = item.Action;
                _catalogIndex = item.Index;
            }
            else
            {
                _catalogIndex = -1;
            }

            if (_image != null)
            {
                _image.color = _hasItem ? _visibleColor : Color.clear;
                _image.raycastTarget = presentation.Visible && _hasItem;
            }

            if (_button != null)
            {
                _button.interactable = presentation.Visible && _hasItem;
            }
        }

        /// <summary>
        /// 유효한 슬롯을 클릭하면 실제 카탈로그 인덱스를 포함한 디버그 지급 의도를 발행한다.
        /// </summary>
        private void HandleClicked()
        {
            if (!_hasItem || _catalogIndex < 0)
            {
                return;
            }

            PocUiEvents.RequestDebugResourceAction(new DebugResourceActionRequest(_action, _catalogIndex));
        }

        /// <summary>
        /// 현재 슬롯 카테고리에 맞는 프레젠테이션 목록을 반환한다.
        /// </summary>
        private IReadOnlyList<DebugGrantItemPresentation> GetItems(DebugResourcePresentation presentation)
        {
            return _category == DebugGrantCategory.Resource
                ? presentation.ResourceGrantItems
                : presentation.SpecialGrantItems;
        }
    }
}
