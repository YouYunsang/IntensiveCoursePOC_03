using UnityEngine;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 귀환 확인 팝업의 확인/취소 버튼 의도를 UI 이벤트로 전달한다.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class ReturnConfirmationButtonView : MonoBehaviour
    {
        [SerializeField, Tooltip("이 버튼이 수행할 귀환 확인 동작입니다.")]
        private ReturnConfirmationAction _action;

        // 같은 GameObject의 Button을 캐시한다.
        private Button _button;

        /// <summary>
        /// Inspector에서 같은 GameObject의 Button을 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _button = GetComponent<Button>();
        }

        /// <summary>
        /// 런타임에서 Button을 캐시하고 클릭 이벤트를 등록한다.
        /// </summary>
        private void Awake()
        {
            _button ??= GetComponent<Button>();
            _button?.onClick.AddListener(HandleClicked);
        }

        /// <summary>
        /// 파괴 시 Button 클릭 이벤트를 해제한다.
        /// </summary>
        private void OnDestroy()
        {
            _button?.onClick.RemoveListener(HandleClicked);
        }

        /// <summary>
        /// 설정된 동작에 따라 확인 또는 취소 UI 이벤트를 발행한다.
        /// </summary>
        private void HandleClicked()
        {
            if (_action == ReturnConfirmationAction.Confirm)
            {
                PocUiEvents.ConfirmReturn();
                return;
            }

            PocUiEvents.CancelReturn();
        }
    }
}
