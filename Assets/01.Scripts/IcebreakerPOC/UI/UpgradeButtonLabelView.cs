using UnityEngine;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 업그레이드 버튼의 UPGRADE/RESOURCE SHORT/MAX 상태 문구를 표시한다.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public sealed class UpgradeButtonLabelView : MonoBehaviour
    {
        [SerializeField, Tooltip("부모 Button이 담당하는 업그레이드 종류입니다.")]
        private UpgradeType _type;

        // 같은 GameObject의 UI Text를 캐시한다.
        private Text _text;

        /// <summary>
        /// Inspector에서 같은 GameObject의 Text를 캐시한다.
        /// </summary>
        private void Reset()
        {
            _text = GetComponent<Text>();
        }

        /// <summary>
        /// 런타임에서 같은 GameObject의 Text를 캐시한다.
        /// </summary>
        private void Awake()
        {
            _text ??= GetComponent<Text>();
        }

        /// <summary>
        /// 업그레이드 카드 상태 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            PocUiEvents.UpgradeCardChanged += HandlePresentation;
        }

        /// <summary>
        /// 비활성화 시 카드 상태 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            PocUiEvents.UpgradeCardChanged -= HandlePresentation;
        }

        /// <summary>
        /// 자신의 업그레이드 종류와 일치하는 버튼 상태 문구를 표시한다.
        /// </summary>
        private void HandlePresentation(UpgradeCardPresentation presentation)
        {
            if (_text != null && presentation.Type == _type)
            {
                _text.text = presentation.ButtonText;
            }
        }
    }
}
