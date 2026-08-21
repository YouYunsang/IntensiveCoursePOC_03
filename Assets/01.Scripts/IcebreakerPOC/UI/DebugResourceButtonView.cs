using UnityEngine;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 디버그 자원 패널 Button 클릭을 데이터 인덱스가 포함된 UI 의도로 변환한다.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class DebugResourceButtonView : MonoBehaviour
    {
        [SerializeField, Tooltip("이 버튼이 수행할 디버그 자원 동작입니다.")]
        private DebugResourceAction _action;

        [SerializeField, Tooltip("개별 일반 자원 또는 특수 화물 지급 시 사용할 카탈로그 인덱스입니다.")]
        private int _index = -1;

        [SerializeField, Tooltip("같은 GameObject의 Button입니다. Reset에서 자동 연결됩니다.")]
        private Button _button;

        /// <summary>
        /// Inspector 추가 시 같은 GameObject의 Button을 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _button = GetComponent<Button>();
        }

        /// <summary>
        /// Button 클릭 콜백을 등록한다.
        /// </summary>
        private void OnEnable()
        {
            _button ??= GetComponent<Button>();
            _button?.onClick.AddListener(HandleClicked);
        }

        /// <summary>
        /// 비활성화 시 Button 클릭 콜백을 제거한다.
        /// </summary>
        private void OnDisable()
        {
            _button?.onClick.RemoveListener(HandleClicked);
        }

        /// <summary>
        /// 클릭을 게임 시스템 직접 호출 없이 디버그 UI 의도 이벤트로 전달한다.
        /// </summary>
        private void HandleClicked()
        {
            PocUiEvents.RequestDebugResourceAction(new DebugResourceActionRequest(_action, _index));
        }
    }
}
