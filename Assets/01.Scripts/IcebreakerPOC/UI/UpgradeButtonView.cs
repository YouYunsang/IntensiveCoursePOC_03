using UnityEngine;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 업그레이드 Button의 구매 가능 상태와 클릭 의도를 처리한다.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class UpgradeButtonView : MonoBehaviour
    {
        [SerializeField, Tooltip("이 Button이 요청할 업그레이드 종류입니다.")]
        private UpgradeType _type;

        // 같은 GameObject의 Button을 캐시한다.
        private Button _button;

        /// <summary>
        /// Inspector에서 같은 GameObject의 Button을 캐시한다.
        /// </summary>
        private void Reset()
        {
            _button = GetComponent<Button>();
        }

        /// <summary>
        /// 같은 GameObject의 Button을 캐시하고 클릭 콜백을 등록한다.
        /// </summary>
        private void Awake()
        {
            _button ??= GetComponent<Button>();
            _button?.onClick.AddListener(HandleClick);
        }

        /// <summary>
        /// 업그레이드 카드 상태 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            PocUiEvents.UpgradeCardChanged += HandlePresentation;
        }

        /// <summary>
        /// 비활성화 시 카드 상태 이벤트를 해제한다.
        /// </summary>
        private void OnDisable()
        {
            PocUiEvents.UpgradeCardChanged -= HandlePresentation;
        }

        /// <summary>
        /// 파괴 시 Button 클릭 콜백을 제거한다.
        /// </summary>
        private void OnDestroy()
        {
            _button?.onClick.RemoveListener(HandleClick);
        }

        /// <summary>
        /// 자신의 업그레이드 카드 구매 가능 여부만 Button 상태에 반영한다.
        /// </summary>
        private void HandlePresentation(UpgradeCardPresentation presentation)
        {
            if (_button != null && presentation.Type == _type)
            {
                _button.interactable = presentation.CanPurchase;
            }
        }

        /// <summary>
        /// 클릭을 직접 UpgradeService에 보내지 않고 UI 의도 이벤트로 전달한다.
        /// </summary>
        private void HandleClick()
        {
            PocUiEvents.RequestUpgrade(_type);
        }
    }
}
