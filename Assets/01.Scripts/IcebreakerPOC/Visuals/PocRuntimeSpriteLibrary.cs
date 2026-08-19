using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// POC 임시 아트 에셋 참조가 누락되어도 플레이 가능한 최소 시각 요소를 제공하는 런타임 Sprite 라이브러리다.
    /// </summary>
    public static class PocRuntimeSpriteLibrary
    {
        private const int TEXTURE_SIZE = 32;
        private const float PIXELS_PER_UNIT = 32f;
        private const float CIRCLE_RADIUS_RATIO = 0.46f;

        private static Texture2D _squareTexture;
        private static Texture2D _circleTexture;
        private static Sprite _squareSprite;
        private static Sprite _circleSprite;

        /// <summary>공유 사각 Sprite를 반환하며 최초 접근 시에만 생성한다.</summary>
        public static Sprite Square => _squareSprite != null ? _squareSprite : CreateSquareSprite();

        /// <summary>공유 원형 Sprite를 반환하며 최초 접근 시에만 생성한다.</summary>
        public static Sprite Circle => _circleSprite != null ? _circleSprite : CreateCircleSprite();

        /// <summary>
        /// Enter Play Mode Options에서 Domain Reload가 꺼져 있어도 새 플레이 세션에서 정적 참조를 재사용하지 않도록 초기화한다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeCache()
        {
            _squareTexture = null;
            _circleTexture = null;
            _squareSprite = null;
            _circleSprite = null;
        }

        /// <summary>
        /// 1 유닛 크기의 흰색 사각 Sprite를 한 번만 생성해 공유한다.
        /// </summary>
        private static Sprite CreateSquareSprite()
        {
            _squareTexture = CreateTexture(false, "POC_RuntimeSquareTexture");
            _squareSprite = CreateSprite(_squareTexture, "POC_RuntimeSquareSprite");
            return _squareSprite;
        }

        /// <summary>
        /// 1 유닛 크기의 투명 배경 원형 Sprite를 한 번만 생성해 공유한다.
        /// </summary>
        private static Sprite CreateCircleSprite()
        {
            _circleTexture = CreateTexture(true, "POC_RuntimeCircleTexture");
            _circleSprite = CreateSprite(_circleTexture, "POC_RuntimeCircleSprite");
            return _circleSprite;
        }

        /// <summary>
        /// 지정 형태의 Point Filter Texture를 생성해 POC 픽셀 스타일에 맞춘다.
        /// </summary>
        private static Texture2D CreateTexture(bool circle, string textureName)
        {
            Texture2D texture = new(TEXTURE_SIZE, TEXTURE_SIZE, TextureFormat.RGBA32, false)
            {
                name = textureName,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            Color32[] pixels = new Color32[TEXTURE_SIZE * TEXTURE_SIZE];
            Vector2 center = new((TEXTURE_SIZE - 1) * 0.5f, (TEXTURE_SIZE - 1) * 0.5f);
            float radius = TEXTURE_SIZE * CIRCLE_RADIUS_RATIO;

            for (int y = 0; y < TEXTURE_SIZE; y++)
            {
                for (int x = 0; x < TEXTURE_SIZE; x++)
                {
                    bool visible = !circle || Vector2.Distance(new Vector2(x, y), center) <= radius;
                    pixels[y * TEXTURE_SIZE + x] = visible
                        ? new Color32(255, 255, 255, 255)
                        : new Color32(255, 255, 255, 0);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        /// <summary>
        /// 생성한 Texture를 월드 1 유닛 크기의 FullRect Sprite로 변환한다.
        /// </summary>
        private static Sprite CreateSprite(Texture2D texture, string spriteName)
        {
            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, TEXTURE_SIZE, TEXTURE_SIZE),
                new Vector2(0.5f, 0.5f),
                PIXELS_PER_UNIT);
            sprite.name = spriteName;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
