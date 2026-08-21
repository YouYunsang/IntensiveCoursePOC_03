using UnityEngine;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 탐험 HUD의 귀환 버튼 클릭을 귀환 확인 팝업 요청으로 변환한다.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class ReturnButtonView : MonoBehaviour
    {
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
        /// 클릭을 게임 시스템에 직접 전달하지 않고 UI 확인 흐름으로 전달한다.
        /// </summary>
        private static void HandleClicked()
        {
            PocUiEvents.RequestReturnConfirmation();
        }
    }
}
