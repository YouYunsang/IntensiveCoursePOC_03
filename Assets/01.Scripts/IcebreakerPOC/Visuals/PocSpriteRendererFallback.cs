using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// POC 임시 Sprite 에셋이 누락된 경우 같은 GameObject의 SpriteRenderer에 런타임 대체 Sprite를 연결한다.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class PocSpriteRendererFallback : MonoBehaviour
    {
        private enum SpriteShape
        {
            Square = 0,
            Circle = 1
        }

        [SerializeField, Tooltip("POC 대체 Sprite의 형태입니다.")]
        private SpriteShape _shape = SpriteShape.Square;

        [SerializeField, Tooltip("같은 GameObject의 SpriteRenderer입니다. Reset에서 자동 연결됩니다.")]
        private SpriteRenderer _renderer;

        /// <summary>
        /// Inspector에서 같은 GameObject의 SpriteRenderer를 자동 연결한다.
        /// </summary>
        private void Reset()
        {
            _renderer = GetComponent<SpriteRenderer>();
        }

        /// <summary>
        /// 런타임에 Sprite 참조가 없을 때만 공유 런타임 Sprite를 연결한다.
        /// </summary>
        private void Awake()
        {
            _renderer ??= GetComponent<SpriteRenderer>();
            if (_renderer == null || _renderer.sprite != null)
            {
                return;
            }

            _renderer.sprite = _shape == SpriteShape.Circle
                ? PocRuntimeSpriteLibrary.Circle
                : PocRuntimeSpriteLibrary.Square;
        }
    }
}
