using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// POC 검증용 출항/업그레이드/화물 버리기 키 입력을 Update에서 처리한다.
    /// </summary>
    public sealed class PocKeyboardCommands : MonoBehaviour
    {
        private const int DEBUG_RESOURCE_GRANT_AMOUNT = 30;

        [SerializeField, Tooltip("F8 POC 테스트 자원 지급에 사용할 6종 자원 목록입니다.")]
        private IceWorldGenerationConfig _worldConfig;

        [SerializeField, Tooltip("F7 POC 특수 화물 해동/전시 테스트에 사용할 카탈로그입니다.")]
        private SpecialCargoCatalog _specialCargoCatalog;

        private readonly List<string> _cargoResourceIds = new();
        private int _selectedCargoIndex;

        public string SelectedCargoId => _cargoResourceIds.Count == 0 ? string.Empty : _cargoResourceIds[Mathf.Clamp(_selectedCargoIndex, 0, _cargoResourceIds.Count - 1)];

        /// <summary>
        /// HUD에서 사용할 화물 목록 스냅샷을 구독한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.CargoChanged += HandleCargoChanged;
        }

        /// <summary>
        /// 비활성화 시 화물 변경 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.CargoChanged -= HandleCargoChanged;
        }

        /// <summary>
        /// POC 명령 키를 프레임마다 읽어 이벤트/명령 버스로 전달한다.
        /// </summary>
        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.enterKey.wasPressedThisFrame)
            {
                GameplayEvents.RequestRunStart();
            }

            if (keyboard.rKey.wasPressedThisFrame)
            {
                PocUiEvents.RequestReturnConfirmation();
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                PocUiEvents.RequestCargoDropAction(CargoDropAction.Cancel);
                PocUiEvents.CancelReturn();
            }

            if (keyboard.digit1Key.wasPressedThisFrame)
            {
                GameplayEvents.RaiseUpgradeRequested(UpgradeType.Engine);
            }

            if (keyboard.digit2Key.wasPressedThisFrame)
            {
                GameplayEvents.RaiseUpgradeRequested(UpgradeType.Breaker);
            }

            if (keyboard.digit3Key.wasPressedThisFrame)
            {
                GameplayEvents.RaiseUpgradeRequested(UpgradeType.CargoCapacity);
            }

            if (keyboard.leftBracketKey.wasPressedThisFrame)
            {
                CycleCargo(-1);
            }

            if (keyboard.rightBracketKey.wasPressedThisFrame)
            {
                CycleCargo(1);
            }

            if (keyboard.backspaceKey.wasPressedThisFrame && !string.IsNullOrEmpty(SelectedCargoId))
            {
                CargoCommandBus.TryDrop(SelectedCargoId, 1);
            }

            if (keyboard.f6Key.wasPressedThisFrame)
            {
                PocUiEvents.RequestDebugResourceAction(new DebugResourceActionRequest(DebugResourceAction.TogglePanel));
            }

            if (keyboard.f7Key.wasPressedThisFrame)
            {
                GrantDebugSpecialCargo();
            }

            if (keyboard.f8Key.wasPressedThisFrame)
            {
                GrantDebugResources();
            }

            if (keyboard.f9Key.wasPressedThisFrame)
            {
                ProgressionRuntime.ResetSave();
                GameplayEvents.RaisePocMessage("테스트 세이브를 초기화했습니다.");
            }
        }


        /// <summary>
        /// POC 2/3 검증 시간을 줄이기 위해 카탈로그의 첫 거대 자원과 첫 전리품을 Frozen 처리 대기열에 지급한다.
        /// </summary>
        private void GrantDebugSpecialCargo()
        {
            if (_specialCargoCatalog?.Definitions == null)
            {
                return;
            }

            bool giantGranted = false;
            bool trophyGranted = false;
            for (int i = 0; i < _specialCargoCatalog.Definitions.Count; i++)
            {
                SpecialCargoDefinition definition = _specialCargoCatalog.Definitions[i];
                if (definition == null)
                {
                    continue;
                }

                if (!giantGranted && definition.Kind == SpecialCargoKind.GiantResource)
                {
                    ProgressionRuntime.AddFrozenSpecialCargo(definition.Id, definition.Kind, 1);
                    giantGranted = true;
                }
                else if (!trophyGranted && definition.Kind == SpecialCargoKind.Trophy)
                {
                    ProgressionRuntime.AddFrozenSpecialCargo(definition.Id, definition.Kind, 1);
                    trophyGranted = true;
                }

                if (giantGranted && trophyGranted)
                {
                    break;
                }
            }

            GameplayEvents.RaisePocMessage("F7 테스트: 얼어붙은 거대 자원과 전리품을 기지 처리 대기열에 지급했습니다.");
        }

        /// <summary>
        /// 업그레이드 검증 시간을 줄이기 위해 6종 POC 자원을 테스트 수량만큼 기지 창고에 지급한다.
        /// </summary>
        private void GrantDebugResources()
        {
            if (_worldConfig?.Resources == null)
            {
                return;
            }

            Dictionary<string, int> grant = new(System.StringComparer.Ordinal);
            for (int i = 0; i < _worldConfig.Resources.Count; i++)
            {
                ResourceDefinition resource = _worldConfig.Resources[i];
                if (resource != null && !resource.IsFuel)
                {
                    grant[resource.Id] = DEBUG_RESOURCE_GRANT_AMOUNT;
                }
            }

            ProgressionRuntime.AddResources(grant);
            GameplayEvents.RaisePocMessage($"테스트용 자원을 종류별 {DEBUG_RESOURCE_GRANT_AMOUNT}개 지급했습니다.");
        }

        /// <summary>
        /// 현재 적재된 자원 ID 목록을 정렬해 선택 인덱스를 안전하게 유지한다.
        /// </summary>
        private void HandleCargoChanged(CargoSnapshot snapshot)
        {
            _cargoResourceIds.Clear();
            if (snapshot?.ItemCounts != null)
            {
                _cargoResourceIds.AddRange(snapshot.ItemCounts.Where(pair => pair.Value > 0).Select(pair => pair.Key).OrderBy(id => id));
            }

            _selectedCargoIndex = _cargoResourceIds.Count == 0 ? 0 : Mathf.Clamp(_selectedCargoIndex, 0, _cargoResourceIds.Count - 1);
        }

        /// <summary>
        /// 화물이 꽉 찼을 때 버릴 자원을 선택할 수 있도록 이전/다음 항목으로 이동한다.
        /// </summary>
        private void CycleCargo(int direction)
        {
            if (_cargoResourceIds.Count == 0)
            {
                return;
            }

            _selectedCargoIndex = (_selectedCargoIndex + direction + _cargoResourceIds.Count) % _cargoResourceIds.Count;
            GameplayEvents.RaisePocMessage($"버릴 화물 선택: {ResolveCargoDisplayName(SelectedCargoId)} / 백스페이스: 1개 버리기");
        }

        /// <summary>
        /// 일반 자원과 특수 화물 카탈로그를 순서대로 조회해 선택 화물의 표시 이름을 반환한다.
        /// </summary>
        private string ResolveCargoDisplayName(string cargoId)
        {
            if (_worldConfig?.Resources != null)
            {
                for (int i = 0; i < _worldConfig.Resources.Count; i++)
                {
                    ResourceDefinition resource = _worldConfig.Resources[i];
                    if (resource != null && string.Equals(resource.Id, cargoId, System.StringComparison.Ordinal))
                    {
                        return resource.DisplayName;
                    }
                }
            }

            SpecialCargoDefinition special = _specialCargoCatalog != null ? _specialCargoCatalog.FindById(cargoId) : null;
            return special != null ? special.DisplayName : cargoId;
        }
    }
}
