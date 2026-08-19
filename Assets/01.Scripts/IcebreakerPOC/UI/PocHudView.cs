using UnityEngine;
using UnityEngine.UI;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// PocHudViewModel 문자열만 표시하고 게임 원본 데이터에는 접근하지 않는 HUD View다.
    /// </summary>
    public sealed class PocHudView : MonoBehaviour
    {
        [SerializeField, Tooltip("같은 GameObject의 PocHudViewModel입니다. Reset에서 자동 연결됩니다.")]
        private PocHudViewModel _viewModel;

        [SerializeField, Tooltip("상태/조작법을 표시할 UI Text입니다.")]
        private Text _statusText;

        [SerializeField, Tooltip("최근 시스템 안내 메시지를 표시할 UI Text입니다.")]
        private Text _messageText;

        /// <summary>
        /// Inspector에서 같은 GameObject의 ViewModel을 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _viewModel = GetComponent<PocHudViewModel>();
        }

        /// <summary>
        /// 런타임 안전을 위해 누락된 자기 ViewModel 참조만 보완한다.
        /// </summary>
        private void Awake()
        {
            _viewModel ??= GetComponent<PocHudViewModel>();
        }

        /// <summary>
        /// ViewModel 변경 이벤트를 구독하고 첫 화면을 갱신한다.
        /// </summary>
        private void OnEnable()
        {
            if (_viewModel != null)
            {
                _viewModel.Changed += Refresh;
                Refresh();
            }
        }

        /// <summary>
        /// 비활성화 시 ViewModel 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            if (_viewModel != null)
            {
                _viewModel.Changed -= Refresh;
            }
        }

        /// <summary>
        /// ViewModel이 이미 가공한 문자열을 Text 컴포넌트에 반영한다.
        /// </summary>
        private void Refresh()
        {
            if (_viewModel == null)
            {
                return;
            }

            if (_statusText != null)
            {
                _statusText.text = _viewModel.StatusText;
            }

            if (_messageText != null)
            {
                _messageText.text = _viewModel.MessageText;
            }
        }
    }
}
