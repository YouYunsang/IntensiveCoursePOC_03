using UnityEngine;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 작업 취소 버튼 클릭을 ViewModel 요청 이벤트로 전달한다.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class ProcessingCancelButtonView : MonoBehaviour
    {
        [SerializeField, Tooltip("같은 GameObject의 Button입니다. Reset에서 자동 연결됩니다.")]
        private Button _button;

        /// <summary>
        /// 같은 GameObject의 Button을 Inspector에서 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _button = GetComponent<Button>();
        }

        /// <summary>
        /// 버튼 클릭 리스너를 등록한다.
        /// </summary>
        private void OnEnable()
        {
            _button ??= GetComponent<Button>();
            if (_button != null)
            {
                _button.onClick.AddListener(HandleClicked);
            }
        }

        /// <summary>
        /// 비활성화 시 버튼 클릭 리스너를 해제한다.
        /// </summary>
        private void OnDisable()
        {
            if (_button != null)
            {
                _button.onClick.RemoveListener(HandleClicked);
            }
        }

        /// <summary>
        /// 현재 작업을 취소하되 이미 발생한 해동 손실은 영구 품질에 남기도록 요청한다.
        /// </summary>
        private void HandleClicked()
        {
            PocUiEvents.RequestProcessingCancel();
        }
    }
}
