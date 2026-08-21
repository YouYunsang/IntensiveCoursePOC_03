using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 화물 아이콘 선택과 1개/10개/전부 버리기 의도를 실제 CargoCommandBus 명령으로 변환한다.
    /// </summary>
    public sealed class CargoDropViewModel : MonoBehaviour
    {
        [SerializeField, Tooltip("일반 화물 ID를 정적 자원 데이터로 변환하는 월드 설정입니다.")]
        private IceWorldGenerationConfig _worldConfig;

        [SerializeField, Tooltip("특수 화물 ID를 정적 데이터로 변환하는 카탈로그입니다.")]
        private SpecialCargoCatalog _specialCargoCatalog;

        // 버리기 가능 수량을 판단할 최신 화물 스냅샷이다.
        private CargoSnapshot _snapshot;
        // 탐험 중에만 버리기를 허용하기 위한 현재 런 상태다.
        private RunState _runState = RunState.AtBase;
        // 현재 버리기 팝업에서 선택한 화물 ID다.
        private string _selectedItemId;
        // 버리기 팝업의 논리적 열림 상태다.
        private bool _isOpen;

        /// <summary>
        /// 화물 스냅샷, 런 상태, 화물 버리기 UI 의도를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.CargoChanged += HandleCargoChanged;
            GameplayEvents.RunStateChanged += HandleRunStateChanged;
            PocUiEvents.CargoDropMenuRequested += HandleMenuRequested;
            PocUiEvents.CargoDropActionRequested += HandleActionRequested;
            PocUiEvents.ReturnConfirmationRequested += CloseMenu;
            PocUiEvents.RefreshRequested += Publish;
        }

        /// <summary>
        /// 비활성화 시 화물 버리기 관련 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.CargoChanged -= HandleCargoChanged;
            GameplayEvents.RunStateChanged -= HandleRunStateChanged;
            PocUiEvents.CargoDropMenuRequested -= HandleMenuRequested;
            PocUiEvents.CargoDropActionRequested -= HandleActionRequested;
            PocUiEvents.ReturnConfirmationRequested -= CloseMenu;
            PocUiEvents.RefreshRequested -= Publish;
        }

        /// <summary>
        /// 모든 팝업 View 활성화 이후 숨김 상태를 초기 발행한다.
        /// </summary>
        private void Start()
        {
            Publish();
        }

        /// <summary>
        /// 화물 변화 후 선택 화물이 사라졌으면 팝업을 닫고, 남아 있으면 표시 수량을 갱신한다.
        /// </summary>
        private void HandleCargoChanged(CargoSnapshot snapshot)
        {
            _snapshot = snapshot;
            if (_isOpen && GetSelectedAmount() <= 0)
            {
                CloseMenu();
                return;
            }

            if (_isOpen)
            {
                Publish();
            }
        }

        /// <summary>
        /// 탐험을 벗어나면 열린 화물 버리기 팝업을 강제로 닫는다.
        /// </summary>
        private void HandleRunStateChanged(RunState state)
        {
            _runState = state;
            if (_runState != RunState.Exploring)
            {
                CloseMenu();
            }
        }

        /// <summary>
        /// 탐험 중 유효한 화물 아이콘을 클릭했을 때 해당 화물을 선택하고 팝업을 연다.
        /// </summary>
        private void HandleMenuRequested(string itemId)
        {
            if (_runState != RunState.Exploring || string.IsNullOrWhiteSpace(itemId) || _snapshot?.ItemCounts == null)
            {
                return;
            }

            if (!_snapshot.ItemCounts.TryGetValue(itemId, out int amount) || amount <= 0)
            {
                return;
            }

            _selectedItemId = itemId;
            _isOpen = true;
            Publish();
        }

        /// <summary>
        /// 팝업 버튼 동작에 따라 선택 화물을 지정 수량만큼 버리거나 팝업을 취소한다.
        /// </summary>
        private void HandleActionRequested(CargoDropAction action)
        {
            if (action == CargoDropAction.Cancel)
            {
                CloseMenu();
                return;
            }

            if (!_isOpen || _runState != RunState.Exploring)
            {
                return;
            }

            int currentAmount = GetSelectedAmount();
            if (currentAmount <= 0)
            {
                CloseMenu();
                return;
            }

            CargoItemDefinition definition = FindDefinition(_selectedItemId);
            bool isSpecialCargo = definition is SpecialCargoDefinition;
            int amount = action switch
            {
                CargoDropAction.DropOne => 1,
                CargoDropAction.DropTen => isSpecialCargo ? 0 : Mathf.Min(10, currentAmount),
                CargoDropAction.DropAll => currentAmount,
                _ => 0
            };

            if (amount > 0)
            {
                CargoCommandBus.TryDrop(_selectedItemId, amount);
            }

            CloseMenu();
        }

        /// <summary>
        /// 현재 선택 화물의 개수와 총 무게를 포함한 팝업 표시 데이터를 발행한다.
        /// </summary>
        private void Publish()
        {
            if (!_isOpen || _runState != RunState.Exploring)
            {
                PocUiEvents.RaiseCargoDropMenuChanged(new CargoDropMenuPresentation(false, string.Empty, string.Empty, false, false, false));
                return;
            }

            int amount = GetSelectedAmount();
            CargoItemDefinition definition = FindDefinition(_selectedItemId);
            if (amount <= 0 || definition == null)
            {
                CloseMenu();
                return;
            }

            bool isSpecialCargo = definition is SpecialCargoDefinition;
            PocUiEvents.RaiseCargoDropMenuChanged(new CargoDropMenuPresentation(
                true,
                $"{definition.DisplayName} 버리기",
                $"현재 {amount}개 · 총 {definition.UnitWeight * amount:0.0} kg",
                amount >= 1,
                !isSpecialCargo && amount >= 10,
                amount >= 1));
        }

        /// <summary>
        /// 현재 스냅샷에서 선택 화물 수량을 안전하게 반환한다.
        /// </summary>
        private int GetSelectedAmount()
        {
            if (_snapshot?.ItemCounts == null || string.IsNullOrWhiteSpace(_selectedItemId))
            {
                return 0;
            }

            return _snapshot.ItemCounts.TryGetValue(_selectedItemId, out int amount) ? amount : 0;
        }

        /// <summary>
        /// 일반 자원과 특수 화물 카탈로그에서 화물 ID에 대응하는 정의를 찾는다.
        /// </summary>
        private CargoItemDefinition FindDefinition(string itemId)
        {
            if (_worldConfig?.Resources != null)
            {
                for (int i = 0; i < _worldConfig.Resources.Count; i++)
                {
                    ResourceDefinition resource = _worldConfig.Resources[i];
                    if (resource != null && string.Equals(resource.Id, itemId, System.StringComparison.Ordinal))
                    {
                        return resource;
                    }
                }
            }

            return _specialCargoCatalog != null ? _specialCargoCatalog.FindById(itemId) : null;
        }

        /// <summary>
        /// 선택 정보를 지우고 버리기 팝업을 숨긴다.
        /// </summary>
        private void CloseMenu()
        {
            _isOpen = false;
            _selectedItemId = null;
            PocUiEvents.RaiseCargoDropMenuChanged(new CargoDropMenuPresentation(false, string.Empty, string.Empty, false, false, false));
        }
    }
}
