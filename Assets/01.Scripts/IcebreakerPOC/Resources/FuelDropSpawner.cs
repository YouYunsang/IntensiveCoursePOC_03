using System;
using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 빙하 파괴 시 희귀 확률로 연료 자원을 추가 방출한다.
    /// </summary>
    public sealed class FuelDropSpawner : MonoBehaviour
    {
        private const int RANDOM_SEED_MULTIPLIER = 397;
        private const int RANDOM_SEED_SALT = 0x51F15EED;
        [SerializeField, Tooltip("빙하 파괴 시 연료 등장 확률을 포함한 연료 설정입니다.")]
        private FuelConfig _fuelConfig;

        [SerializeField, Tooltip("즉시 연료로 흡수될 특수 ResourceDefinition입니다.")]
        private ResourceDefinition _fuelResource;

        private System.Random _random;

        /// <summary>
        /// 런 시작과 빙하 파괴 이벤트를 구독한다.
        /// </summary>
        private void OnEnable()
        {
            GameplayEvents.RunStarted += HandleRunStarted;
            GameplayEvents.IceDestroyed += HandleIceDestroyed;
        }

        /// <summary>
        /// 비활성화 시 이벤트 구독을 해제한다.
        /// </summary>
        private void OnDisable()
        {
            GameplayEvents.RunStarted -= HandleRunStarted;
            GameplayEvents.IceDestroyed -= HandleIceDestroyed;
        }

        /// <summary>
        /// 런 시드에서 독립적인 연료 드롭 난수 스트림을 생성한다.
        /// </summary>
        private void HandleRunStarted(RunStartContext context)
        {
            _random = new System.Random(unchecked(context.Seed * RANDOM_SEED_MULTIPLIER) ^ RANDOM_SEED_SALT);
        }

        /// <summary>
        /// 빙하 한 단위 파괴마다 확률을 굴려 연료 파편을 생성한다.
        /// </summary>
        private void HandleIceDestroyed(Vector2 worldPosition, int tier)
        {
            if (_fuelConfig == null || _fuelResource == null || _random == null)
            {
                return;
            }

            if (_random.NextDouble() <= _fuelConfig.FuelDropChance)
            {
                GameplayEvents.RaiseResourceBurstRequested(new ResourceBurstRequest(_fuelResource, 1, worldPosition));
            }
        }
    }
}
