using UnityEngine;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 기지 출항 Button을 ViewModel 의도로 변환하고 현재 출항 가능 상태만 표시한다.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class DepartButtonView : MonoBehaviour
    {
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
        /// Button 클릭 콜백을 한 번 등록한다.
        /// </summary>
        private void Awake()
        {
            _button ??= GetComponent<Button>();
            _button?.onClick.AddListener(HandleClick);
        }

        /// <summary>
        /// 기지 화면 상태 변경을 구독한다.
        /// </summary>
        private void OnEnable()
        {
            PocUiEvents.BaseMenuChanged += HandlePresentation;
        }

        /// <summary>
        /// 비활성화 시 기지 화면 상태 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            PocUiEvents.BaseMenuChanged -= HandlePresentation;
        }

        /// <summary>
        /// 파괴 시 Button 클릭 콜백을 제거한다.
        /// </summary>
        private void OnDestroy()
        {
            _button?.onClick.RemoveListener(HandleClick);
        }

        /// <summary>
        /// ViewModel이 계산한 출항 가능 여부를 Button interactable에 반영한다.
        /// </summary>
        private void HandlePresentation(BaseMenuPresentation presentation)
        {
            if (_button != null)
            {
                _button.interactable = presentation.CanDepart;
            }
        }

        /// <summary>
        /// 클릭을 게임 시스템에 직접 전달하지 않고 UI 의도 이벤트로 변환한다.
        /// </summary>
        private static void HandleClick()
        {
            PocUiEvents.RequestDepart();
        }
    }
}
