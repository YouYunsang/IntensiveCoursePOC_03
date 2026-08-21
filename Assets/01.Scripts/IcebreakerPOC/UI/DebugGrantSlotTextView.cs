using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 디버그 개별 지급 슬롯의 라벨을 런타임 카탈로그 프레젠테이션에서 표시한다.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public sealed class DebugGrantSlotTextView : MonoBehaviour
    {
        [SerializeField, Tooltip("이 슬롯이 표시할 디버그 지급 카테고리입니다.")]
        private DebugGrantCategory _category;

        [SerializeField, Min(0), Tooltip("카테고리 목록에서 표시할 0 기반 슬롯 인덱스입니다.")]
        private int _slotIndex;

        [SerializeField, Tooltip("같은 GameObject의 Text입니다. Reset에서 자동 연결됩니다.")]
        private Text _text;

        /// <summary>
        /// Inspector에서 같은 GameObject의 Text를 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _text = GetComponent<Text>();
        }

        /// <summary>
        /// 디버그 프레젠테이션 변경을 구독한다.
        /// </summary>
        private void OnEnable()
        {
            _text ??= GetComponent<Text>();
            PocUiEvents.DebugResourceChanged += HandlePresentation;
            PocUiEvents.RequestRefresh();
        }

        /// <summary>
        /// 비활성화 시 디버그 프레젠테이션 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            PocUiEvents.DebugResourceChanged -= HandlePresentation;
        }

        /// <summary>
        /// 현재 슬롯에 데이터가 있으면 라벨을 표시하고 없으면 빈 문자열로 숨긴다.
        /// </summary>
        private void HandlePresentation(DebugResourcePresentation presentation)
        {
            if (_text == null)
            {
                return;
            }

            IReadOnlyList<DebugGrantItemPresentation> items = _category == DebugGrantCategory.Resource
                ? presentation.ResourceGrantItems
                : presentation.SpecialGrantItems;

            _text.text = items != null && _slotIndex >= 0 && _slotIndex < items.Count
                ? items[_slotIndex].Label
                : string.Empty;
        }
    }
}
