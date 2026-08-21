using UnityEngine;

namespace IcebreakerRoguelite.POC
{
    /// <summary>
    /// 외부 파티클 프리팹의 Material 누락 여부와 정렬 순서를 한 곳에서 보정해 POC 연출이 항상 보이도록 한다.
    /// </summary>
    public static class PocParticleVisualUtility
    {
        private const string URP_PARTICLE_SHADER = "Universal Render Pipeline/Particles/Unlit";
        private const string STANDARD_PARTICLE_SHADER = "Particles/Standard Unlit";
        private const string SPRITE_SHADER = "Sprites/Default";
        private const string UNLIT_TRANSPARENT_SHADER = "Unlit/Transparent";

        private static Material _sharedFallbackMaterial;

        /// <summary>
        /// Enter Play Mode Options에서 Domain Reload가 꺼져 있어도 이전 플레이 세션의 런타임 Material 참조를 재사용하지 않도록 한다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeCache()
        {
            _sharedFallbackMaterial = null;
        }

        /// <summary>
        /// 파티클 하위 Renderer를 한 번 순회해 누락 Material을 공용 폴백으로 교체하고 지정 정렬 순서를 적용한다.
        /// </summary>
        public static void PrepareParticleHierarchy(GameObject root, int sortingOrder)
        {
            if (root == null)
            {
                return;
            }

            ParticleSystemRenderer[] renderers = root.GetComponentsInChildren<ParticleSystemRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                ParticleSystemRenderer renderer = renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                if (renderer.sharedMaterial == null)
                {
                    renderer.sharedMaterial = GetFallbackMaterial();
                }

                renderer.sortingOrder = sortingOrder;
            }
        }

        /// <summary>
        /// 현재 프로젝트에서 사용 가능한 투명 Unlit 계열 Shader를 찾아 파티클용 공유 Material을 최초 한 번만 생성한다.
        /// </summary>
        private static Material GetFallbackMaterial()
        {
            if (_sharedFallbackMaterial != null)
            {
                return _sharedFallbackMaterial;
            }

            Shader shader = Shader.Find(URP_PARTICLE_SHADER)
                ?? Shader.Find(STANDARD_PARTICLE_SHADER)
                ?? Shader.Find(SPRITE_SHADER)
                ?? Shader.Find(UNLIT_TRANSPARENT_SHADER);

            if (shader == null)
            {
                Debug.LogError("[Icebreaker POC] 파티클 폴백 Material에 사용할 투명 Shader를 찾지 못했습니다.");
                return null;
            }

            _sharedFallbackMaterial = new Material(shader)
            {
                name = "POC_RuntimeParticleFallback",
                hideFlags = HideFlags.HideAndDontSave
            };
            return _sharedFallbackMaterial;
        }
    }
}
