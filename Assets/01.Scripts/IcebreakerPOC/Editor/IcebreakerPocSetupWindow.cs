#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using IcebreakerRoguelite.POC;

namespace IcebreakerRoguelite.POC.Editor
{
    /// <summary>
    /// 빈 Assets 프로젝트에서도 POC 데이터와 테스트 씬을 한 번에 생성해 빠르게 검증할 수 있게 한다.
    /// </summary>
    public static class IcebreakerPocSetupWindow
    {
        private const string DATA_ROOT = "Assets/07.Data/IcebreakerPOC/Generated";
        private const string ART_ROOT = "Assets/03.Art/IcebreakerPOC/Generated";
        private const string SQUARE_SPRITE_PATH = ART_ROOT + "/PocSquare.png";
        private const string CIRCLE_SPRITE_PATH = ART_ROOT + "/PocCircle.png";
        private const string PARTICLE_ROOT = "Assets/07.Data/IcebreakerPOC/Prefabs";
        private const string FIRE_PARTICLE_PATH = PARTICLE_ROOT + "/FireParticle.prefab";
        private const string ICE_BREAK_PARTICLE_PATH = PARTICLE_ROOT + "/IceBreakParticle.prefab";
        private const string SCENE_PATH = "Assets/00.Scenes/IcebreakerPOC.unity";
        private const string DOTWEEN_DEFINE = "ICEBREAKER_DOTWEEN";
        private const int DEBUG_RESOURCE_SLOT_COUNT = 6;
        private const int DEBUG_SPECIAL_SLOT_COUNT = 6;
        private const int CARGO_HUD_SLOT_COUNT = 12;

        /// <summary>
        /// POC용 데이터, 임시 아트, 테스트 씬을 새로 만들거나 기존 생성물을 갱신한다.
        /// </summary>
        [MenuItem("Tools/Icebreaker POC/Create or Refresh POC Scene")]
        public static void CreateOrRefreshPocScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EnsureFolders();

            Sprite squareSprite = CreateOrUpdateSprite(SQUARE_SPRITE_PATH, false, new Color32(255, 255, 255, 255));
            Sprite circleSprite = CreateOrUpdateSprite(CIRCLE_SPRITE_PATH, true, new Color32(255, 255, 255, 255));

            IceTierDefinition[] iceTiers = CreateIceTiers();
            Tile[] iceTiles = CreateIceTiles(squareSprite, iceTiers);
            ResourceDefinition[] resources = CreateResources(squareSprite);
            ResourceDefinition fuelResource = CreateFuelResource(circleSprite);
            SpecialCargoDefinition[] specialCargoDefinitions = CreateSpecialCargoDefinitions(resources, circleSprite);
            SpecialCargoCatalog specialCargoCatalog = CreateSpecialCargoCatalog(specialCargoDefinitions);
            SpecialDiscoveryConfig specialDiscoveryConfig = CreateSpecialDiscoveryConfig();
            BaseProcessingConfig baseProcessingConfig = CreateBaseProcessingConfig();

            ShipMovementConfig movementConfig = CreateMovementConfig();
            BreakerConfig breakerConfig = CreateBreakerConfig();
            FuelConfig fuelConfig = CreateFuelConfig();
            CargoConfig cargoConfig = CreateCargoConfig();
            RadarConfig radarConfig = CreateRadarConfig();
            RunConfig runConfig = CreateRunConfig();
            FeedbackConfig feedbackConfig = CreateFeedbackConfig();
            IceWorldGenerationConfig worldConfig = CreateWorldConfig(iceTiers, iceTiles, resources);
            UpgradeCatalog upgradeCatalog = CreateUpgradeCatalog(resources);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            GameObject fireParticlePrefab = LoadOptionalParticlePrefab(FIRE_PARTICLE_PATH, "FireParticle");
            GameObject iceBreakParticlePrefab = LoadOptionalParticlePrefab(ICE_BREAK_PARTICLE_PATH, "IceBreakParticle");

            CreateScene(
                squareSprite,
                circleSprite,
                movementConfig,
                breakerConfig,
                fuelConfig,
                cargoConfig,
                radarConfig,
                runConfig,
                feedbackConfig,
                worldConfig,
                upgradeCatalog,
                fuelResource,
                specialCargoCatalog,
                specialDiscoveryConfig,
                baseProcessingConfig,
                fireParticlePrefab,
                iceBreakParticlePrefab);

            // Scene 생성 직후 Scripting Define 변경으로 Assembly Reload가 발생하면 새 씬 직렬화가 흔들릴 수 있으므로
            // DOTween 통합은 별도 메뉴에서 명시적으로 활성화한다.
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "쇄빙선 POC",
                $"POC 씬을 생성했습니다.\n\n{SCENE_PATH}\n\n실행 후 출항 버튼 또는 엔터 키로 탐사를 시작하세요.",
                "확인");
        }

        /// <summary>
        /// DOTween이 설치되어 있으면 조건부 컴파일 심볼을 추가해 DOTween 연출 경로를 활성화한다.
        /// </summary>
        [MenuItem("Tools/Icebreaker POC/Enable DOTween Integration If Installed")]
        public static void EnableDotweenIntegrationFromMenu()
        {
            EnableDotweenIntegrationIfInstalled(true);
        }

        /// <summary>
        /// POC 세이브 파일을 Editor 메뉴에서 삭제한다.
        /// </summary>
        [MenuItem("Tools/Icebreaker POC/Reset POC Save")]
        public static void ResetPocSave()
        {
            ProgressionRuntime.ResetSave();
            Debug.Log("[쇄빙선 POC] POC 세이브를 초기화했습니다.");
        }

        /// <summary>
        /// 생성물 저장 폴더를 Unity AssetDatabase 기준으로 보장한다.
        /// </summary>
        private static void EnsureFolders()
        {
            EnsureFolder("Assets", "07.Data");
            EnsureFolder("Assets/07.Data", "IcebreakerPOC");
            EnsureFolder("Assets/07.Data/IcebreakerPOC", "Generated");
            EnsureFolder("Assets/07.Data/IcebreakerPOC", "Prefabs");
            EnsureFolder("Assets", "03.Art");
            EnsureFolder("Assets/03.Art", "IcebreakerPOC");
            EnsureFolder("Assets/03.Art/IcebreakerPOC", "Generated");
            EnsureFolder("Assets", "00.Scenes");
        }

        /// <summary>
        /// 지정 부모 폴더 아래에 자식 폴더가 없으면 생성한다.
        /// </summary>
        private static void EnsureFolder(string parent, string child)
        {
            string path = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        /// <summary>
        /// 패치에 포함된 파티클 프리팹을 불러오며 누락되어도 핵심 게임 루프는 생성할 수 있도록 경고만 남긴다.
        /// </summary>
        private static GameObject LoadOptionalParticlePrefab(string assetPath, string displayName)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[Icebreaker POC] {displayName} 프리팹을 찾지 못했습니다: {assetPath}");
            }

            return prefab;
        }

        /// <summary>
        /// 사각형 또는 원형 POC Sprite PNG를 만들고 Sprite Import 설정을 적용한다.
        /// </summary>
        private static Sprite CreateOrUpdateSprite(string assetPath, bool circle, Color32 color)
        {
            const int textureSize = 64;
            Texture2D texture = new(textureSize, textureSize, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[textureSize * textureSize];
            Vector2 center = new((textureSize - 1) * 0.5f, (textureSize - 1) * 0.5f);
            float radius = textureSize * 0.48f;

            for (int y = 0; y < textureSize; y++)
            {
                for (int x = 0; x < textureSize; x++)
                {
                    bool visible = !circle || Vector2.Distance(new Vector2(x, y), center) <= radius;
                    pixels[y * textureSize + x] = visible ? color : new Color32(255, 255, 255, 0);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();

            string fullPath = Path.GetFullPath(assetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? string.Empty);
            File.WriteAllBytes(fullPath, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = textureSize;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().FirstOrDefault();
            if (sprite == null || !EditorUtility.IsPersistent(sprite))
            {
                Debug.LogWarning($"[쇄빙선 POC] '{assetPath}'의 영구 Sprite 임포트에 실패했습니다. 런타임 대체 시각 요소를 사용합니다.");
                return null;
            }

            return sprite;
        }

        /// <summary>
        /// 거리 진행에 사용할 4단계 내부 빙하 데이터 샘플을 생성한다.
        /// </summary>
        private static IceTierDefinition[] CreateIceTiers()
        {
            float[] durability = { 18f, 55f, 130f, 280f };
            Color[] colors =
            {
                new(0.72f, 0.9f, 1f, 1f),
                new(0.45f, 0.75f, 0.95f, 1f),
                new(0.3f, 0.52f, 0.82f, 1f),
                new(0.24f, 0.35f, 0.62f, 1f)
            };

            IceTierDefinition[] result = new IceTierDefinition[durability.Length];
            for (int i = 0; i < result.Length; i++)
            {
                IceTierDefinition asset = GetOrCreateAsset<IceTierDefinition>($"{DATA_ROOT}/IceTier_{i + 1}.asset");
                SerializedObject serialized = new(asset);
                serialized.FindProperty("_strengthTier").intValue = i + 1;
                serialized.FindProperty("_durability").floatValue = durability[i];
                serialized.FindProperty("_debugColor").colorValue = colors[i];
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
                result[i] = asset;
            }

            return result;
        }

        /// <summary>
        /// 빙하 단계 색상이 적용된 Tile 에셋을 생성한다.
        /// </summary>
        private static Tile[] CreateIceTiles(Sprite sprite, IReadOnlyList<IceTierDefinition> iceTiers)
        {
            Tile[] result = new Tile[iceTiers.Count];
            for (int i = 0; i < result.Length; i++)
            {
                string path = $"{DATA_ROOT}/IceTile_{i + 1}.asset";
                Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    AssetDatabase.CreateAsset(tile, path);
                }

                tile.sprite = sprite;
                tile.color = iceTiers[i].DebugColor;
                tile.colliderType = Tile.ColliderType.Sprite;
                EditorUtility.SetDirty(tile);
                result[i] = tile;
            }

            return result;
        }

        /// <summary>
        /// 이름이 미확정인 POC 일반 자원 6종을 데이터 중심 placeholder로 생성한다.
        /// </summary>
        private static ResourceDefinition[] CreateResources(Sprite iconSprite)
        {
            float[] weights = { 1f, 1.4f, 2f, 3.2f, 5f, 7.5f };
            float[] minimumDistances = { 0f, 25f, 70f, 120f, 180f, 260f };
            float[] spawnWeights = { 5f, 4f, 3.2f, 2.3f, 1.4f, 0.8f };
            int[] iceTiers = { 1, 1, 2, 2, 3, 4 };
            Color[] colors =
            {
                new(0.9f, 0.75f, 0.35f, 1f),
                new(0.75f, 0.55f, 0.35f, 1f),
                new(0.55f, 0.85f, 0.55f, 1f),
                new(0.55f, 0.75f, 0.95f, 1f),
                new(0.8f, 0.55f, 0.95f, 1f),
                new(1f, 0.45f, 0.65f, 1f)
            };

            ResourceDefinition[] result = new ResourceDefinition[6];
            for (int i = 0; i < result.Length; i++)
            {
                ResourceDefinition asset = GetOrCreateAsset<ResourceDefinition>($"{DATA_ROOT}/Resource_{i + 1:00}.asset");
                SerializedObject serialized = new(asset);
                serialized.FindProperty("_id").stringValue = $"resource_{i + 1:00}";
                serialized.FindProperty("_displayName").stringValue = $"자원 {i + 1:00}";
                serialized.FindProperty("_icon").objectReferenceValue = iconSprite;
                serialized.FindProperty("_debugColor").colorValue = colors[i];
                serialized.FindProperty("_unitWeight").floatValue = weights[i];
                serialized.FindProperty("_minimumSpawnDistance").floatValue = minimumDistances[i];
                serialized.FindProperty("_spawnWeight").floatValue = spawnWeights[i];
                serialized.FindProperty("_iceTier").intValue = iceTiers[i];
                serialized.FindProperty("_isFuel").boolValue = false;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
                result[i] = asset;
            }

            return result;
        }

        /// <summary>
        /// 빙하 파괴 시 희귀하게 등장하고 흡수 즉시 연료를 회복하는 특수 자원을 생성한다.
        /// </summary>
        private static ResourceDefinition CreateFuelResource(Sprite iconSprite)
        {
            ResourceDefinition asset = GetOrCreateAsset<ResourceDefinition>($"{DATA_ROOT}/FuelResource.asset");
            SerializedObject serialized = new(asset);
            serialized.FindProperty("_id").stringValue = "fuel_pickup";
            serialized.FindProperty("_displayName").stringValue = "연료";
            serialized.FindProperty("_icon").objectReferenceValue = iconSprite;
            serialized.FindProperty("_debugColor").colorValue = new Color(0.95f, 0.35f, 0.25f, 1f);
            serialized.FindProperty("_unitWeight").floatValue = 0.01f;
            serialized.FindProperty("_isFuel").boolValue = true;
            serialized.FindProperty("_fuelRestoreAmount").floatValue = 18f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        /// <summary>
        /// POC 2/3 검증용 거대 자원 2종과 전리품 2종을 데이터 중심 placeholder로 생성한다.
        /// </summary>
        private static SpecialCargoDefinition[] CreateSpecialCargoDefinitions(IReadOnlyList<ResourceDefinition> resources, Sprite iconSprite)
        {
            string giantOnePath = $"{DATA_ROOT}/GiantResource_01.asset";
            bool isGiantOneNew = AssetDatabase.LoadAssetAtPath<GiantResourceDefinition>(giantOnePath) == null;
            GiantResourceDefinition giantOne = GetOrCreateAsset<GiantResourceDefinition>(giantOnePath);
            SerializedObject giantOneSerialized = new(giantOne);
            giantOneSerialized.FindProperty("_id").stringValue = "giant_resource_01";
            giantOneSerialized.FindProperty("_displayName").stringValue = "압축 결정핵";
            giantOneSerialized.FindProperty("_icon").objectReferenceValue = iconSprite;
            giantOneSerialized.FindProperty("_debugColor").colorValue = new Color(0.4f, 0.85f, 1f, 1f);
            giantOneSerialized.FindProperty("_unitWeight").floatValue = 18f;
            if (isGiantOneNew)
            {
                giantOneSerialized.FindProperty("_minimumSpawnDistance").floatValue = 55f;
                giantOneSerialized.FindProperty("_spawnWeight").floatValue = 1.2f;
            }
            giantOneSerialized.FindProperty("_iceTier").intValue = 2;
            giantOneSerialized.FindProperty("_baseSaleValue").intValue = 0;
            giantOneSerialized.FindProperty("_subjectColor").colorValue = new Color(0.25f, 0.85f, 1f, 1f);
            giantOneSerialized.FindProperty("_outputResource").objectReferenceValue = resources != null && resources.Count > 3 ? resources[3] : null;
            giantOneSerialized.FindProperty("_baseYieldAmount").intValue = 22;
            giantOneSerialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(giantOne);

            string giantTwoPath = $"{DATA_ROOT}/GiantResource_02.asset";
            bool isGiantTwoNew = AssetDatabase.LoadAssetAtPath<GiantResourceDefinition>(giantTwoPath) == null;
            GiantResourceDefinition giantTwo = GetOrCreateAsset<GiantResourceDefinition>(giantTwoPath);
            SerializedObject giantTwoSerialized = new(giantTwo);
            giantTwoSerialized.FindProperty("_id").stringValue = "giant_resource_02";
            giantTwoSerialized.FindProperty("_displayName").stringValue = "고대 광물 덩어리";
            giantTwoSerialized.FindProperty("_icon").objectReferenceValue = iconSprite;
            giantTwoSerialized.FindProperty("_debugColor").colorValue = new Color(0.95f, 0.4f, 0.7f, 1f);
            giantTwoSerialized.FindProperty("_unitWeight").floatValue = 24f;
            if (isGiantTwoNew)
            {
                giantTwoSerialized.FindProperty("_minimumSpawnDistance").floatValue = 140f;
                giantTwoSerialized.FindProperty("_spawnWeight").floatValue = 0.65f;
            }
            giantTwoSerialized.FindProperty("_iceTier").intValue = 4;
            giantTwoSerialized.FindProperty("_baseSaleValue").intValue = 0;
            giantTwoSerialized.FindProperty("_subjectColor").colorValue = new Color(1f, 0.28f, 0.62f, 1f);
            giantTwoSerialized.FindProperty("_outputResource").objectReferenceValue = resources != null && resources.Count > 5 ? resources[5] : null;
            giantTwoSerialized.FindProperty("_baseYieldAmount").intValue = 34;
            giantTwoSerialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(giantTwo);

            string mammothPath = $"{DATA_ROOT}/Trophy_Mammoth.asset";
            bool isMammothNew = AssetDatabase.LoadAssetAtPath<TrophyDefinition>(mammothPath) == null;
            TrophyDefinition mammoth = GetOrCreateAsset<TrophyDefinition>(mammothPath);
            SerializedObject mammothSerialized = new(mammoth);
            mammothSerialized.FindProperty("_id").stringValue = "trophy_mammoth";
            mammothSerialized.FindProperty("_displayName").stringValue = "얼어붙은 매머드";
            mammothSerialized.FindProperty("_icon").objectReferenceValue = iconSprite;
            mammothSerialized.FindProperty("_debugColor").colorValue = new Color(0.86f, 0.66f, 0.42f, 1f);
            mammothSerialized.FindProperty("_unitWeight").floatValue = 20f;
            if (isMammothNew)
            {
                mammothSerialized.FindProperty("_minimumSpawnDistance").floatValue = 85f;
                mammothSerialized.FindProperty("_spawnWeight").floatValue = 0.9f;
            }
            mammothSerialized.FindProperty("_iceTier").intValue = 3;
            mammothSerialized.FindProperty("_baseSaleValue").intValue = 160;
            mammothSerialized.FindProperty("_subjectColor").colorValue = new Color(0.72f, 0.47f, 0.28f, 1f);
            mammothSerialized.FindProperty("_goldPerRun").intValue = 24;
            mammothSerialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(mammoth);

            string relicPath = $"{DATA_ROOT}/Trophy_Relic.asset";
            bool isRelicNew = AssetDatabase.LoadAssetAtPath<TrophyDefinition>(relicPath) == null;
            TrophyDefinition relic = GetOrCreateAsset<TrophyDefinition>(relicPath);
            SerializedObject relicSerialized = new(relic);
            relicSerialized.FindProperty("_id").stringValue = "trophy_ancient_relic";
            relicSerialized.FindProperty("_displayName").stringValue = "고대 탐사대 유물";
            relicSerialized.FindProperty("_icon").objectReferenceValue = iconSprite;
            relicSerialized.FindProperty("_debugColor").colorValue = new Color(0.55f, 1f, 0.82f, 1f);
            relicSerialized.FindProperty("_unitWeight").floatValue = 13f;
            if (isRelicNew)
            {
                relicSerialized.FindProperty("_minimumSpawnDistance").floatValue = 160f;
                relicSerialized.FindProperty("_spawnWeight").floatValue = 0.55f;
            }
            relicSerialized.FindProperty("_iceTier").intValue = 4;
            relicSerialized.FindProperty("_baseSaleValue").intValue = 260;
            relicSerialized.FindProperty("_subjectColor").colorValue = new Color(0.28f, 0.95f, 0.68f, 1f);
            relicSerialized.FindProperty("_goldPerRun").intValue = 40;
            relicSerialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(relic);

            return new SpecialCargoDefinition[] { giantOne, giantTwo, mammoth, relic };
        }

        /// <summary>
        /// 필드 생성/세이브/기지 처리가 공통으로 사용할 특수 화물 카탈로그를 생성한다.
        /// </summary>
        private static SpecialCargoCatalog CreateSpecialCargoCatalog(IReadOnlyList<SpecialCargoDefinition> definitions)
        {
            SpecialCargoCatalog catalog = GetOrCreateAsset<SpecialCargoCatalog>($"{DATA_ROOT}/SpecialCargoCatalog.asset");
            SerializedObject serialized = new(catalog);
            SerializedProperty list = serialized.FindProperty("_definitions");
            list.arraySize = definitions != null ? definitions.Count : 0;
            for (int i = 0; i < list.arraySize; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = definitions[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        /// <summary>
        /// 특수 발견물의 희귀 생성 확률과 해방 후 자원선 회수 속도를 생성한다.
        /// </summary>
        private static SpecialDiscoveryConfig CreateSpecialDiscoveryConfig()
        {
            string path = $"{DATA_ROOT}/SpecialDiscoveryConfig.asset";
            SpecialDiscoveryConfig existing = AssetDatabase.LoadAssetAtPath<SpecialDiscoveryConfig>(path);
            if (existing != null)
            {
                return existing;
            }

            SpecialDiscoveryConfig config = GetOrCreateAsset<SpecialDiscoveryConfig>(path);
            SerializedObject serialized = new(config);
            serialized.FindProperty("_spawnChancePerChunk").floatValue = 0.12f;
            serialized.FindProperty("_encasedRadius").floatValue = 1.6f;
            serialized.FindProperty("_iceDurabilityMultiplier").floatValue = 1.35f;
            serialized.FindProperty("_pickupMoveSpeed").floatValue = 7.5f;
            serialized.FindProperty("_storeDistance").floatValue = 0.35f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
            return config;
        }

        /// <summary>
        /// 해동 브러시, 과열 손실, 드릴 작업 감각을 조절하는 POC 작업 설정을 생성한다.
        /// </summary>
        private static BaseProcessingConfig CreateBaseProcessingConfig()
        {
            BaseProcessingConfig config = GetOrCreateAsset<BaseProcessingConfig>($"{DATA_ROOT}/BaseProcessingConfig.asset");
            SerializedObject serialized = new(config);
            serialized.FindProperty("_columns").intValue = 14;
            serialized.FindProperty("_rows").intValue = 10;
            serialized.FindProperty("_thawSecondsPerCell").floatValue = 0.18f;
            serialized.FindProperty("_flameBrushRadiusCells").floatValue = 1.45f;
            serialized.FindProperty("_overheatDamagePerSecond").floatValue = 0.45f;
            serialized.FindProperty("_drillSecondsPerCell").floatValue = 0.13f;
            serialized.FindProperty("_drillBrushRadiusCells").floatValue = 0.8f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
            return config;
        }

        /// <summary>
        /// POC 쇄빙선 이동 설정을 생성한다.
        /// </summary>
        private static ShipMovementConfig CreateMovementConfig()
        {
            ShipMovementConfig asset = GetOrCreateAsset<ShipMovementConfig>($"{DATA_ROOT}/ShipMovementConfig.asset");
            SetFloat(asset, "_maxForwardSpeed", 7f);
            SetFloat(asset, "_maxReverseSpeed", 2.8f);
            SetFloat(asset, "_acceleration", 5.2f);
            SetFloat(asset, "_deceleration", 2.4f);
            SetFloat(asset, "_turnSpeed", 110f);
            SetFloat(asset, "_stationaryTurnFactor", 0.32f);
            SetFloat(asset, "_lateralGrip", 7f);
            SetFloat(asset, "_velocityResponse", 5f);
            return asset;
        }

        /// <summary>
        /// POC 쇄빙기 레벨 4단계와 등급 차이 판정을 생성한다.
        /// </summary>
        private static BreakerConfig CreateBreakerConfig()
        {
            BreakerConfig asset = GetOrCreateAsset<BreakerConfig>($"{DATA_ROOT}/BreakerConfig.asset");
            SerializedObject serialized = new(asset);
            SerializedProperty levels = serialized.FindProperty("_levels");
            levels.arraySize = 4;
            int[] tiers = { 1, 2, 3, 4 };
            float[] dps = { 24f, 38f, 58f, 82f };
            for (int i = 0; i < levels.arraySize; i++)
            {
                SerializedProperty level = levels.GetArrayElementAtIndex(i);
                level.FindPropertyRelative("_breakerTier").intValue = tiers[i];
                level.FindPropertyRelative("_damagePerSecond").floatValue = dps[i];
            }

            serialized.FindProperty("_overTierDamageMultiplier").floatValue = 2.75f;
            serialized.FindProperty("_sameTierDamageMultiplier").floatValue = 1f;
            serialized.FindProperty("_underTierDamageMultiplier").floatValue = 0.18f;
            serialized.FindProperty("_blockedTierGap").intValue = 2;
            serialized.FindProperty("_blockedBounceImpulse").floatValue = 5f;
            serialized.FindProperty("_blockedHullDamage").floatValue = 7f;
            serialized.FindProperty("_speedHullDamageFactor").floatValue = 0.75f;
            serialized.FindProperty("_frontContactDotMinimum").floatValue = 0.1f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        /// <summary>
        /// 엔진 레벨에 따라 연료 소비량이 줄어드는 POC 설정을 생성한다.
        /// </summary>
        private static FuelConfig CreateFuelConfig()
        {
            FuelConfig asset = GetOrCreateAsset<FuelConfig>($"{DATA_ROOT}/FuelConfig.asset");
            SerializedObject serialized = new(asset);
            serialized.FindProperty("_maxFuel").floatValue = 100f;
            serialized.FindProperty("_movementFuelPerSecond").floatValue = 0.16f;
            serialized.FindProperty("_fuelDropChance").floatValue = 0.04f;
            SerializedProperty levels = serialized.FindProperty("_engineLevels");
            levels.arraySize = 4;
            float[] multipliers = { 1f, 0.82f, 0.66f, 0.52f };
            for (int i = 0; i < levels.arraySize; i++)
            {
                levels.GetArrayElementAtIndex(i).FindPropertyRelative("_consumptionMultiplier").floatValue = multipliers[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        /// <summary>
        /// 화물 최대 무게, 개척 경로 추종, 자석 흡수 수치를 생성한다.
        /// </summary>
        private static CargoConfig CreateCargoConfig()
        {
            CargoConfig asset = GetOrCreateAsset<CargoConfig>($"{DATA_ROOT}/CargoConfig.asset");
            SerializedObject serialized = new(asset);
            SerializedProperty capacities = serialized.FindProperty("_capacityLevels");
            capacities.arraySize = 4;
            float[] maxWeights = { 28f, 42f, 60f, 82f };
            for (int i = 0; i < capacities.arraySize; i++)
            {
                capacities.GetArrayElementAtIndex(i).FindPropertyRelative("_maxWeight").floatValue = maxWeights[i];
            }

            serialized.FindProperty("_pathSampleDistance").floatValue = 0.55f;
            serialized.FindProperty("_followDistance").floatValue = 4f;
            serialized.FindProperty("_followSpeed").floatValue = 5.4f;
            serialized.FindProperty("_catchUpSpeedMultiplier").floatValue = 1.75f;
            serialized.FindProperty("_catchUpDistance").floatValue = 8f;
            serialized.FindProperty("_recoveryDistance").floatValue = 17f;
            serialized.FindProperty("_magnetRadius").floatValue = 7.5f;
            serialized.FindProperty("_magnetSpeed").floatValue = 11f;
            serialized.FindProperty("_storeDistance").floatValue = 0.32f;
            serialized.FindProperty("_scatterImpulse").floatValue = 2.8f;
            serialized.FindProperty("_scatterDuration").floatValue = 0.5f;
            serialized.FindProperty("_initialPickupPoolSize").intValue = 48;
            serialized.FindProperty("_maxPickupPoolSize").intValue = 180;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        /// <summary>
        /// 플레이어 중심 근거리 레이더 설정을 생성한다.
        /// </summary>
        private static RadarConfig CreateRadarConfig()
        {
            RadarConfig asset = GetOrCreateAsset<RadarConfig>($"{DATA_ROOT}/RadarConfig.asset");
            SetFloat(asset, "_scanRadius", 18f);
            SetFloat(asset, "_scanInterval", 0.14f);
            SetInt(asset, "_maxTargets", 64);
            SetFloat(asset, "_approximateDirectionRadius", 0.82f);

            SerializedObject serialized = new(asset);
            serialized.Update();
            EnsureRadarColor(serialized, "_resourceBlipColor", Color.yellow);
            EnsureRadarColor(serialized, "_giantResourceBlipColor", Color.magenta);
            EnsureRadarColor(serialized, "_trophyBlipColor", Color.cyan);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        /// <summary>
        /// 기존 RadarConfig를 보존하면서 새 색상 필드가 비어 있는 경우에만 기본 색상을 채운다.
        /// </summary>
        private static void EnsureRadarColor(SerializedObject serialized, string propertyName, Color defaultColor)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property != null && property.colorValue.a <= 0f)
            {
                property.colorValue = defaultColor;
            }
        }

        /// <summary>
        /// 선체 내구도와 귀환 지점 조건을 생성한다.
        /// </summary>
        private static RunConfig CreateRunConfig()
        {
            RunConfig asset = GetOrCreateAsset<RunConfig>($"{DATA_ROOT}/RunConfig.asset");
            SetFloat(asset, "_maxHull", 100f);
            SetFloat(asset, "_minimumTravelDistanceBeforeReturn", 12f);
            SetFloat(asset, "_returnZoneRadius", 2.8f);
            SetInt(asset, "_seed", 0);
            return asset;
        }

        /// <summary>
        /// 카메라 추종과 쇄빙 진동 설정을 생성한다.
        /// </summary>
        private static FeedbackConfig CreateFeedbackConfig()
        {
            FeedbackConfig asset = GetOrCreateAsset<FeedbackConfig>($"{DATA_ROOT}/FeedbackConfig.asset");
            SetFloat(asset, "_followSmoothTime", 0.14f);
            SetFloat(asset, "_shakeDuration", 0.11f);
            SetFloat(asset, "_shakeStrength", 0.14f);
            SetInt(asset, "_shakeVibrato", 10);
            SetFloat(asset, "_shakeRandomness", 90f);
            SetFloat(asset, "_fallbackShakeFrequency", 40f);
            return asset;
        }

        /// <summary>
        /// 거리별 난이도, Tile+대형 오브젝트 혼합, 6종 자원 절차 생성 설정을 생성한다.
        /// </summary>
        private static IceWorldGenerationConfig CreateWorldConfig(IReadOnlyList<IceTierDefinition> iceTiers, IReadOnlyList<Tile> tiles, IReadOnlyList<ResourceDefinition> resources)
        {
            IceWorldGenerationConfig asset = GetOrCreateAsset<IceWorldGenerationConfig>($"{DATA_ROOT}/IceWorldGenerationConfig.asset");
            SerializedObject serialized = new(asset);
            serialized.FindProperty("_chunkSize").intValue = 12;
            serialized.FindProperty("_cellSize").floatValue = 1f;
            serialized.FindProperty("_activeChunkRadius").intValue = 2;
            serialized.FindProperty("_startClearRadius").floatValue = 7f;
            serialized.FindProperty("_resourceDepositChancePerChunk").floatValue = 0.34f;
            serialized.FindProperty("_resourceYieldRange").vector2IntValue = new Vector2Int(3, 7);
            serialized.FindProperty("_largeDepositRadius").floatValue = 1.15f;

            SerializedProperty bands = serialized.FindProperty("_distanceBands");
            bands.arraySize = 4;
            float[] minimumDistances = { 0f, 70f, 160f, 280f };
            for (int i = 0; i < bands.arraySize; i++)
            {
                SerializedProperty band = bands.GetArrayElementAtIndex(i);
                band.FindPropertyRelative("_minimumDistance").floatValue = minimumDistances[i];
                band.FindPropertyRelative("_iceTier").objectReferenceValue = iceTiers[i];
                band.FindPropertyRelative("_tile").objectReferenceValue = tiles[i];
            }

            SerializedProperty resourceList = serialized.FindProperty("_resources");
            resourceList.arraySize = resources.Count;
            for (int i = 0; i < resources.Count; i++)
            {
                resourceList.GetArrayElementAtIndex(i).objectReferenceValue = resources[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        /// <summary>
        /// POC에서 검증할 3종 업그레이드의 placeholder 비용을 생성한다.
        /// </summary>
        private static UpgradeCatalog CreateUpgradeCatalog(IReadOnlyList<ResourceDefinition> resources)
        {
            UpgradeCatalog asset = GetOrCreateAsset<UpgradeCatalog>($"{DATA_ROOT}/UpgradeCatalog.asset");
            SerializedObject serialized = new(asset);
            SerializedProperty tracks = serialized.FindProperty("_tracks");
            tracks.arraySize = 3;

            ConfigureUpgradeTrack(tracks.GetArrayElementAtIndex(0), UpgradeType.Engine, resources, new[]
            {
                new[] { (0, 8) },
                new[] { (0, 12), (1, 5) },
                new[] { (1, 10), (2, 6) }
            });

            ConfigureUpgradeTrack(tracks.GetArrayElementAtIndex(1), UpgradeType.Breaker, resources, new[]
            {
                new[] { (0, 10) },
                new[] { (1, 10), (2, 4) },
                new[] { (2, 10), (3, 5) }
            });

            ConfigureUpgradeTrack(tracks.GetArrayElementAtIndex(2), UpgradeType.CargoCapacity, resources, new[]
            {
                new[] { (0, 7), (1, 4) },
                new[] { (1, 9), (2, 5) },
                new[] { (2, 8), (3, 5) }
            });

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        /// <summary>
        /// 한 업그레이드 트랙의 레벨별 자원 비용 배열을 SerializedProperty에 기록한다.
        /// </summary>
        private static void ConfigureUpgradeTrack(SerializedProperty track, UpgradeType type, IReadOnlyList<ResourceDefinition> resources, IReadOnlyList<(int resourceIndex, int amount)[]> costs)
        {
            track.FindPropertyRelative("_type").enumValueIndex = (int)type;
            SerializedProperty levels = track.FindPropertyRelative("_levelCosts");
            levels.arraySize = costs.Count;

            for (int levelIndex = 0; levelIndex < costs.Count; levelIndex++)
            {
                SerializedProperty level = levels.GetArrayElementAtIndex(levelIndex);
                SerializedProperty costArray = level.FindPropertyRelative("_costs");
                costArray.arraySize = costs[levelIndex].Length;
                for (int costIndex = 0; costIndex < costs[levelIndex].Length; costIndex++)
                {
                    (int resourceIndex, int amount) cost = costs[levelIndex][costIndex];
                    SerializedProperty costProperty = costArray.GetArrayElementAtIndex(costIndex);
                    costProperty.FindPropertyRelative("_resource").objectReferenceValue = resources[cost.resourceIndex];
                    costProperty.FindPropertyRelative("_amount").intValue = cost.amount;
                }
            }
        }

        /// <summary>
        /// 모든 런타임 컴포넌트를 조립한 독립 테스트 씬을 생성한다.
        /// </summary>
        private static void CreateScene(
            Sprite squareSprite,
            Sprite circleSprite,
            ShipMovementConfig movementConfig,
            BreakerConfig breakerConfig,
            FuelConfig fuelConfig,
            CargoConfig cargoConfig,
            RadarConfig radarConfig,
            RunConfig runConfig,
            FeedbackConfig feedbackConfig,
            IceWorldGenerationConfig worldConfig,
            UpgradeCatalog upgradeCatalog,
            ResourceDefinition fuelResource,
            SpecialCargoCatalog specialCargoCatalog,
            SpecialDiscoveryConfig specialDiscoveryConfig,
            BaseProcessingConfig baseProcessingConfig,
            GameObject fireParticlePrefab,
            GameObject iceBreakParticlePrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateSystems(circleSprite, fuelConfig, cargoConfig, runConfig, upgradeCatalog, fuelResource, worldConfig, specialCargoCatalog, iceBreakParticlePrefab);
            CreateWorld(squareSprite, circleSprite, worldConfig, specialCargoCatalog, specialDiscoveryConfig);
            CreatePlayer(squareSprite, movementConfig, breakerConfig, fuelConfig, cargoConfig, radarConfig, runConfig);
            CreateCargoShip(squareSprite, cargoConfig);
            CreateReturnZone(circleSprite, runConfig);
            Camera mainCamera = CreateCamera(feedbackConfig);
            CreateEventSystem();
            CreateHud(worldConfig, fuelConfig, breakerConfig, cargoConfig, radarConfig, upgradeCatalog, specialCargoCatalog, baseProcessingConfig, circleSprite, squareSprite, fireParticlePrefab, mainCamera);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, SCENE_PATH))
            {
                throw new InvalidOperationException($"Failed to save generated POC scene: {SCENE_PATH}");
            }

            Scene reloadedScene = EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Single);
            RepairCriticalSceneReferences(
                reloadedScene,
                squareSprite,
                circleSprite,
                runConfig,
                worldConfig,
                feedbackConfig,
                upgradeCatalog,
                fuelConfig,
                breakerConfig,
                cargoConfig,
                radarConfig,
                specialCargoCatalog,
                specialDiscoveryConfig,
                baseProcessingConfig,
                fireParticlePrefab,
                iceBreakParticlePrefab);
            EditorSceneManager.MarkSceneDirty(reloadedScene);
            if (!EditorSceneManager.SaveScene(reloadedScene, SCENE_PATH))
            {
                throw new InvalidOperationException($"Failed to save repaired POC scene: {SCENE_PATH}");
            }

            Scene verifiedScene = EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Single);
            ValidateCriticalSceneReferences(verifiedScene, runConfig, worldConfig, feedbackConfig, upgradeCatalog, fuelConfig, breakerConfig, cargoConfig, radarConfig, specialCargoCatalog, specialDiscoveryConfig, baseProcessingConfig, fireParticlePrefab, iceBreakParticlePrefab, squareSprite);
            ValidateVisualSceneState(verifiedScene);
            EnsureSceneInBuildSettings(SCENE_PATH);
        }

        /// <summary>
        /// 런 상태, 업그레이드, 키 입력, 연료 드롭, 자원 풀 시스템을 씬 루트에 생성한다.
        /// </summary>
        private static void CreateSystems(Sprite circleSprite, FuelConfig fuelConfig, CargoConfig cargoConfig, RunConfig runConfig, UpgradeCatalog upgradeCatalog, ResourceDefinition fuelResource, IceWorldGenerationConfig worldConfig, SpecialCargoCatalog specialCargoCatalog, GameObject iceBreakParticlePrefab)
        {
            GameObject systems = new("_Systems");

            RunManager runManager = systems.AddComponent<RunManager>();
            SetReference(runManager, "_config", runConfig);
            SetVector2(runManager, "_spawnPosition", Vector2.zero);

            UpgradeService upgradeService = systems.AddComponent<UpgradeService>();
            SetReference(upgradeService, "_catalog", upgradeCatalog);

            PocKeyboardCommands keyboardCommands = systems.AddComponent<PocKeyboardCommands>();
            SetReference(keyboardCommands, "_worldConfig", worldConfig);
            SetReference(keyboardCommands, "_specialCargoCatalog", specialCargoCatalog);

            TrophyIncomeService trophyIncomeService = systems.AddComponent<TrophyIncomeService>();
            SetReference(trophyIncomeService, "_catalog", specialCargoCatalog);

            FuelDropSpawner fuelDropSpawner = systems.AddComponent<FuelDropSpawner>();
            SetReference(fuelDropSpawner, "_fuelConfig", fuelConfig);
            SetReference(fuelDropSpawner, "_fuelResource", fuelResource);

            ResourcePickupPool pickupPool = systems.AddComponent<ResourcePickupPool>();
            SetReference(pickupPool, "_cargoConfig", cargoConfig);
            SetReference(pickupPool, "_pickupSprite", circleSprite);

            IceBreakParticleFeedback iceBreakParticleFeedback = systems.AddComponent<IceBreakParticleFeedback>();
            SetReference(iceBreakParticleFeedback, "_particlePrefab", iceBreakParticlePrefab);
        }

        /// <summary>
        /// 청크 스트리밍 Tilemap + 대형 자원 빙하 혼합 월드 생성기를 만든다.
        /// </summary>
        private static void CreateWorld(Sprite largeIceSprite, Sprite specialPickupSprite, IceWorldGenerationConfig worldConfig, SpecialCargoCatalog specialCargoCatalog, SpecialDiscoveryConfig specialDiscoveryConfig)
        {
            GameObject world = new("IceWorld");
            Grid grid = world.AddComponent<Grid>();
            grid.cellLayout = GridLayout.CellLayout.Rectangle;
            IceWorldGenerator generator = world.AddComponent<IceWorldGenerator>();
            SetReference(generator, "_config", worldConfig);
            SetReference(generator, "_largeIceSprite", largeIceSprite);
            SetReference(generator, "_specialPickupSprite", specialPickupSprite);
            SetReference(generator, "_specialCargoCatalog", specialCargoCatalog);
            SetReference(generator, "_specialDiscoveryConfig", specialDiscoveryConfig);
            SetReference(generator, "_grid", grid);
        }

        /// <summary>
        /// 플레이어 대표 컴포넌트와 이동/연료/선체/쇄빙/경로/레이더 모듈을 같은 GameObject에 조립한다.
        /// </summary>
        private static void CreatePlayer(Sprite sprite, ShipMovementConfig movementConfig, BreakerConfig breakerConfig, FuelConfig fuelConfig, CargoConfig cargoConfig, RadarConfig radarConfig, RunConfig runConfig)
        {
            GameObject player = new("IcebreakerShip");
            player.tag = "Player";
            player.transform.position = Vector3.zero;
            player.transform.localScale = new Vector3(0.8f, 1.5f, 1f);

            SpriteRenderer renderer = player.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = new Color(0.15f, 0.95f, 0.95f, 1f);
            renderer.sortingOrder = 15;
            PocSpriteRendererFallback visualFallback = player.AddComponent<PocSpriteRendererFallback>();
            SetReference(visualFallback, "_renderer", renderer);
            SetEnum(visualFallback, "_shape", 0);
            RunVisualVisibility visualVisibility = player.AddComponent<RunVisualVisibility>();
            SetReference(visualVisibility, "_renderer", renderer);

            Rigidbody2D rigidbody = player.AddComponent<Rigidbody2D>();
            rigidbody.gravityScale = 0f;
            rigidbody.mass = 3f;
            rigidbody.linearDamping = 0.8f;
            rigidbody.angularDamping = 2f;
            rigidbody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rigidbody.interpolation = RigidbodyInterpolation2D.Interpolate;

            BoxCollider2D collider = player.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(0.82f, 0.92f);

            IcebreakerInputReader input = player.AddComponent<IcebreakerInputReader>();
            IcebreakerMovement movement = player.AddComponent<IcebreakerMovement>();
            IcebreakerFuel fuel = player.AddComponent<IcebreakerFuel>();
            IcebreakerHull hull = player.AddComponent<IcebreakerHull>();
            IcebreakerBreaker breaker = player.AddComponent<IcebreakerBreaker>();
            player.AddComponent<IcebreakerController>();
            ShipPathRecorder pathRecorder = player.AddComponent<ShipPathRecorder>();
            RadarSensor radarSensor = player.AddComponent<RadarSensor>();

            SetReference(movement, "_config", movementConfig);
            SetReference(movement, "_rigidbody", rigidbody);
            SetReference(fuel, "_config", fuelConfig);
            SetReference(fuel, "_movement", movement);
            SetReference(hull, "_config", runConfig);
            SetReference(breaker, "_config", breakerConfig);
            SetReference(breaker, "_rigidbody", rigidbody);
            SetReference(breaker, "_hull", hull);
            SetReference(pathRecorder, "_cargoConfig", cargoConfig);
            SetReference(radarSensor, "_config", radarConfig);

            IcebreakerController controller = player.GetComponent<IcebreakerController>();
            SetReference(controller, "_inputReader", input);
            SetReference(controller, "_movement", movement);
        }

        /// <summary>
        /// 개척 경로를 따라다니고 자원을 적재/흡수하는 자동 화물선을 생성한다.
        /// </summary>
        private static void CreateCargoShip(Sprite sprite, CargoConfig cargoConfig)
        {
            GameObject cargo = new("CargoShip");
            cargo.transform.position = new Vector3(0f, -cargoConfig.FollowDistance, 0f);
            cargo.transform.localScale = new Vector3(0.7f, 1.05f, 1f);

            SpriteRenderer renderer = cargo.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = new Color(0.95f, 0.65f, 0.25f, 1f);
            renderer.sortingOrder = 14;
            PocSpriteRendererFallback visualFallback = cargo.AddComponent<PocSpriteRendererFallback>();
            SetReference(visualFallback, "_renderer", renderer);
            SetEnum(visualFallback, "_shape", 0);
            RunVisualVisibility visualVisibility = cargo.AddComponent<RunVisualVisibility>();
            SetReference(visualVisibility, "_renderer", renderer);

            Rigidbody2D rigidbody = cargo.AddComponent<Rigidbody2D>();
            rigidbody.gravityScale = 0f;
            rigidbody.mass = 2f;
            rigidbody.linearDamping = 2f;
            rigidbody.angularDamping = 3f;
            rigidbody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rigidbody.interpolation = RigidbodyInterpolation2D.Interpolate;

            BoxCollider2D collider = cargo.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(0.85f, 0.9f);

            CargoInventory inventory = cargo.AddComponent<CargoInventory>();
            CargoShipFollower follower = cargo.AddComponent<CargoShipFollower>();
            CargoMagnetEmitter magnet = cargo.AddComponent<CargoMagnetEmitter>();

            SetReference(inventory, "_config", cargoConfig);
            SetReference(follower, "_config", cargoConfig);
            SetReference(follower, "_rigidbody", rigidbody);
            SetReference(magnet, "_config", cargoConfig);
            SetReference(magnet, "_inventory", inventory);
        }

        /// <summary>
        /// 출항 지점과 같은 위치에 최소 탐사 거리 이후 사용할 귀환 트리거를 생성한다.
        /// </summary>
        private static void CreateReturnZone(Sprite sprite, RunConfig runConfig)
        {
            GameObject zone = new("ReturnZone");
            zone.transform.position = Vector3.zero;
            zone.transform.localScale = Vector3.one * (runConfig.ReturnZoneRadius * 2f);

            SpriteRenderer renderer = zone.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = new Color(0.1f, 0.95f, 0.85f, 0.16f);
            renderer.sortingOrder = -5;
            PocSpriteRendererFallback visualFallback = zone.AddComponent<PocSpriteRendererFallback>();
            SetReference(visualFallback, "_renderer", renderer);
            SetEnum(visualFallback, "_shape", 1);

            CircleCollider2D collider = zone.AddComponent<CircleCollider2D>();
            collider.radius = 0.5f;
            collider.isTrigger = true;
            zone.AddComponent<ReturnZone>();
        }

        /// <summary>
        /// 추종 리그와 독립 진동 자식 카메라를 생성해 Follow와 Shake Transform 충돌을 방지한다.
        /// </summary>
        private static Camera CreateCamera(FeedbackConfig feedbackConfig)
        {
            GameObject rig = new("CameraRig");
            rig.transform.position = new Vector3(0f, 0f, -10f);
            CameraRigController follow = rig.AddComponent<CameraRigController>();
            SetReference(follow, "_config", feedbackConfig);

            GameObject cameraObject = new("Main Camera");
            cameraObject.transform.SetParent(rig.transform, false);
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 8f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.025f, 0.055f, 0.075f, 1f);

            CameraShakeFeedback shake = cameraObject.AddComponent<CameraShakeFeedback>();
            SetReference(shake, "_config", feedbackConfig);
            return camera;
        }

        /// <summary>
        /// 새 Input System 기반 UI 클릭을 처리하는 EventSystem을 생성한다.
        /// </summary>
        private static void CreateEventSystem()
        {
            GameObject eventSystemObject = new("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            EventSystem eventSystem = eventSystemObject.GetComponent<EventSystem>();
            eventSystem.sendNavigationEvents = true;
            EditorUtility.SetDirty(eventSystemObject);
        }

        /// <summary>
        /// 기지 메뉴와 탐험 HUD를 분리한 MV 기반 POC UI를 생성한다.
        /// </summary>
        private static void CreateHud(
            IceWorldGenerationConfig worldConfig,
            FuelConfig fuelConfig,
            BreakerConfig breakerConfig,
            CargoConfig cargoConfig,
            RadarConfig radarConfig,
            UpgradeCatalog upgradeCatalog,
            SpecialCargoCatalog specialCargoCatalog,
            BaseProcessingConfig baseProcessingConfig,
            Sprite radarBackgroundSprite,
            Sprite iceSprite,
            GameObject fireParticlePrefab,
            Camera mainCamera)
        {
            GameObject canvasObject = new("POC_UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(BaseMenuViewModel), typeof(BaseOperationsViewModel), typeof(BaseProcessingViewModel), typeof(ExplorationHudViewModel), typeof(CargoHudViewModel), typeof(CargoDropViewModel), typeof(ReturnFlowViewModel), typeof(DebugResourceViewModel));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = mainCamera;
            canvas.planeDistance = 1f;
            canvas.sortingOrder = 10;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            BaseMenuViewModel baseMenuViewModel = canvasObject.GetComponent<BaseMenuViewModel>();
            SetReference(baseMenuViewModel, "_upgradeCatalog", upgradeCatalog);
            SetReference(baseMenuViewModel, "_worldConfig", worldConfig);
            SetReference(baseMenuViewModel, "_fuelConfig", fuelConfig);
            SetReference(baseMenuViewModel, "_breakerConfig", breakerConfig);
            SetReference(baseMenuViewModel, "_cargoConfig", cargoConfig);

            BaseOperationsViewModel baseOperationsViewModel = canvasObject.GetComponent<BaseOperationsViewModel>();
            SetReference(baseOperationsViewModel, "_catalog", specialCargoCatalog);

            BaseProcessingViewModel baseProcessingViewModel = canvasObject.GetComponent<BaseProcessingViewModel>();
            SetReference(baseProcessingViewModel, "_catalog", specialCargoCatalog);
            SetReference(baseProcessingViewModel, "_config", baseProcessingConfig);

            ExplorationHudViewModel explorationViewModel = canvasObject.GetComponent<ExplorationHudViewModel>();
            SetReference(explorationViewModel, "_worldConfig", worldConfig);
            SetReference(explorationViewModel, "_specialCargoCatalog", specialCargoCatalog);

            CargoHudViewModel cargoHudViewModel = canvasObject.GetComponent<CargoHudViewModel>();
            SetReference(cargoHudViewModel, "_worldConfig", worldConfig);
            SetReference(cargoHudViewModel, "_specialCargoCatalog", specialCargoCatalog);

            CargoDropViewModel cargoDropViewModel = canvasObject.GetComponent<CargoDropViewModel>();
            SetReference(cargoDropViewModel, "_worldConfig", worldConfig);
            SetReference(cargoDropViewModel, "_specialCargoCatalog", specialCargoCatalog);

            DebugResourceViewModel debugResourceViewModel = canvasObject.GetComponent<DebugResourceViewModel>();
            SetReference(debugResourceViewModel, "_worldConfig", worldConfig);
            SetReference(debugResourceViewModel, "_specialCargoCatalog", specialCargoCatalog);

            CreateBaseMenu(canvasObject.transform);
            CreateBaseOperationsPanel(canvasObject.transform);
            CreateDebugResourcePanel(canvasObject.transform, worldConfig, specialCargoCatalog);
            CreateExplorationHud(canvasObject.transform);
            CreateRadar(canvasObject.transform, radarBackgroundSprite, radarConfig);
            CreateReturnConfirmationOverlay(canvasObject.transform);
            CreateCargoDropOverlay(canvasObject.transform);
            CreateProcessingOverlay(canvasObject.transform, iceSprite, fireParticlePrefab);
        }

        /// <summary>
        /// 고대비 배경, 자원 현황, 3종 업그레이드 카드, 출항 버튼을 가진 기지 화면을 만든다.
        /// </summary>
        private static void CreateBaseMenu(Transform canvasTransform)
        {
            Color panelColor = new(0.025f, 0.045f, 0.065f, 0.96f);
            Color cardColor = new(0.055f, 0.085f, 0.11f, 0.98f);
            Color accentColor = new(0.1f, 0.92f, 0.9f, 1f);
            Color buttonColor = new(0.08f, 0.52f, 0.56f, 1f);
            Color mutedButtonColor = new(0.18f, 0.25f, 0.28f, 1f);

            GameObject root = CreateUiPanel(canvasTransform, "BaseMenu", new Vector2(0f, 0.5f), new Vector2(1000f, 920f), new Vector2(30f, 0f), panelColor, new Vector2(0f, 0.5f));
            CanvasGroup group = root.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            root.AddComponent<BaseMenuRootView>();
            Outline outline = root.AddComponent<Outline>();
            outline.effectColor = new Color(0.1f, 0.92f, 0.9f, 0.7f);
            outline.effectDistance = new Vector2(2f, -2f);

            CreateUiText(root.transform, "Title", "쇄빙선 기지", new Vector2(0f, 390f), new Vector2(920f, 70f), 42, TextAnchor.MiddleLeft, Color.white);
            CreateUiText(root.transform, "Subtitle", "선박을 정비하고 빙하 지대로 탐사를 떠나세요.", new Vector2(0f, 345f), new Vector2(920f, 40f), 20, TextAnchor.MiddleLeft, new Color(0.65f, 0.82f, 0.86f, 1f));

            GameObject resourcePanel = CreateUiPanel(root.transform, "BaseResources", new Vector2(0.5f, 0.5f), new Vector2(920f, 105f), new Vector2(0f, 265f), new Color(0.02f, 0.07f, 0.09f, 1f));
            CreateUiText(resourcePanel.transform, "Label", "기지 보유 자원", new Vector2(-330f, 28f), new Vector2(220f, 32f), 20, TextAnchor.MiddleLeft, accentColor);
            Text resources = CreateUiText(resourcePanel.transform, "Values", string.Empty, new Vector2(70f, -10f), new Vector2(720f, 70f), 20, TextAnchor.MiddleLeft, Color.white);
            BaseMenuTextView resourcesView = resources.gameObject.AddComponent<BaseMenuTextView>();
            SetEnum(resourcesView, "_field", (int)BaseMenuTextView.Field.Resources);

            CreateUpgradeCard(root.transform, UpgradeType.Engine, new Vector2(0f, 70f), cardColor, buttonColor, mutedButtonColor);
            CreateUpgradeCard(root.transform, UpgradeType.Breaker, new Vector2(0f, -130f), cardColor, buttonColor, mutedButtonColor);
            CreateUpgradeCard(root.transform, UpgradeType.CargoCapacity, new Vector2(0f, -330f), cardColor, buttonColor, mutedButtonColor);

            Text message = CreateUiText(root.transform, "BaseMessage", string.Empty, new Vector2(-120f, -425f), new Vector2(510f, 48f), 18, TextAnchor.MiddleLeft, new Color(0.95f, 0.82f, 0.42f, 1f));
            BaseMenuTextView messageView = message.gameObject.AddComponent<BaseMenuTextView>();
            SetEnum(messageView, "_field", (int)BaseMenuTextView.Field.Message);

            Button debugButton = CreateUiButton(root.transform, "DebugResourceToggle", new Vector2(125f, -420f), new Vector2(170f, 58f), new Color(0.32f, 0.28f, 0.48f, 1f), mutedButtonColor);
            AddDebugResourceButton(debugButton, DebugResourceAction.TogglePanel, -1, "디버그 자원");

            Button departButton = CreateUiButton(root.transform, "DepartButton", new Vector2(350f, -420f), new Vector2(240f, 76f), buttonColor, mutedButtonColor);
            departButton.gameObject.AddComponent<DepartButtonView>();
            CreateUiText(departButton.transform, "Label", "출항", Vector2.zero, new Vector2(250f, 68f), 30, TextAnchor.MiddleCenter, Color.white);
        }

        /// <summary>
        /// 일반 자원 개별 지급, 일괄 지급, 골드, 특수 화물 지급을 위한 숨김 디버그 패널을 생성한다.
        /// </summary>
        private static void CreateDebugResourcePanel(Transform canvasTransform, IceWorldGenerationConfig worldConfig, SpecialCargoCatalog specialCargoCatalog)
        {
            Color panelColor = new(0.035f, 0.045f, 0.07f, 0.99f);
            Color cardColor = new(0.06f, 0.075f, 0.105f, 1f);
            Color buttonColor = new(0.28f, 0.34f, 0.62f, 1f);
            Color specialButtonColor = new(0.45f, 0.25f, 0.5f, 1f);
            Color disabledColor = new(0.16f, 0.18f, 0.22f, 1f);
            Color accentColor = new(0.55f, 0.8f, 1f, 1f);

            GameObject root = CreateUiPanel(canvasTransform, "DebugResourcePanel", new Vector2(0.5f, 0.5f), new Vector2(900f, 1060f), Vector2.zero, panelColor);
            CanvasGroup group = root.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            root.AddComponent<DebugResourceRootView>();
            Outline outline = root.AddComponent<Outline>();
            outline.effectColor = new Color(0.45f, 0.55f, 1f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);

            CreateUiText(root.transform, "Title", "디버그 도구", new Vector2(-10f, 470f), new Vector2(800f, 58f), 34, TextAnchor.MiddleLeft, Color.white);
            CreateUiText(root.transform, "Subtitle", "기지 테스트 전용 · F6으로 열기/닫기", new Vector2(-10f, 428f), new Vector2(800f, 38f), 18, TextAnchor.MiddleLeft, accentColor);

            Text inventory = CreateUiText(root.transform, "Inventory", string.Empty, new Vector2(0f, 350f), new Vector2(790f, 110f), 20, TextAnchor.UpperLeft, Color.white);
            DebugResourceTextView inventoryView = inventory.gameObject.AddComponent<DebugResourceTextView>();
            SetEnum(inventoryView, "_field", (int)DebugResourceTextView.Field.Inventory);

            GameObject normalCard = CreateUiPanel(root.transform, "NormalResourceCard", new Vector2(0.5f, 0.5f), new Vector2(800f, 300f), new Vector2(0f, 145f), cardColor);
            CreateUiText(normalCard.transform, "Label", "일반 자원", new Vector2(-300f, 120f), new Vector2(180f, 34f), 22, TextAnchor.MiddleLeft, accentColor);

            for (int slot = 0; slot < DEBUG_RESOURCE_SLOT_COUNT; slot++)
            {
                int row = slot / 2;
                int column = slot % 2;
                Vector2 position = new(-195f + column * 390f, 62f - row * 62f);
                CreateDebugGrantSlot(normalCard.transform, DebugGrantCategory.Resource, slot, position, new Vector2(350f, 50f), buttonColor, disabledColor);
            }

            Button allResources = CreateUiButton(normalCard.transform, "GrantAllResources", new Vector2(-195f, -122f), new Vector2(350f, 50f), new Color(0.16f, 0.48f, 0.52f, 1f), disabledColor);
            AddDebugResourceButton(allResources, DebugResourceAction.GrantAllResources, -1, "일반 자원 모두 +10");
            Button gold = CreateUiButton(normalCard.transform, "GrantGold", new Vector2(195f, -122f), new Vector2(350f, 50f), new Color(0.55f, 0.42f, 0.12f, 1f), disabledColor);
            AddDebugResourceButton(gold, DebugResourceAction.GrantGold, -1, "골드 +100");

            GameObject specialCard = CreateUiPanel(root.transform, "SpecialCargoCard", new Vector2(0.5f, 0.5f), new Vector2(800f, 220f), new Vector2(0f, -145f), cardColor);
            CreateUiText(specialCard.transform, "Label", "특수 발견물 · 해동 대기열 지급", new Vector2(-240f, 82f), new Vector2(360f, 34f), 22, TextAnchor.MiddleLeft, accentColor);

            for (int slot = 0; slot < DEBUG_SPECIAL_SLOT_COUNT; slot++)
            {
                int row = slot / 2;
                int column = slot % 2;
                Vector2 position = new(-195f + column * 390f, 28f - row * 54f);
                CreateDebugGrantSlot(specialCard.transform, DebugGrantCategory.SpecialCargo, slot, position, new Vector2(350f, 44f), specialButtonColor, disabledColor);
            }

            GameObject upgradeResetCard = CreateUiPanel(root.transform, "UpgradeResetCard", new Vector2(0.5f, 0.5f), new Vector2(800f, 180f), new Vector2(0f, -360f), cardColor);
            CreateUiText(upgradeResetCard.transform, "Label", "업그레이드 초기화 · 자원 환불 없음", new Vector2(-235f, 66f), new Vector2(420f, 34f), 22, TextAnchor.MiddleLeft, new Color(1f, 0.72f, 0.38f, 1f));

            Button resetEngine = CreateUiButton(upgradeResetCard.transform, "ResetEngineUpgrade", new Vector2(-195f, 20f), new Vector2(350f, 44f), new Color(0.42f, 0.28f, 0.2f, 1f), disabledColor);
            AddDebugResourceButton(resetEngine, DebugResourceAction.ResetEngineUpgrade, -1, "엔진 초기화");
            Button resetBreaker = CreateUiButton(upgradeResetCard.transform, "ResetBreakerUpgrade", new Vector2(195f, 20f), new Vector2(350f, 44f), new Color(0.42f, 0.28f, 0.2f, 1f), disabledColor);
            AddDebugResourceButton(resetBreaker, DebugResourceAction.ResetBreakerUpgrade, -1, "쇄빙기 초기화");
            Button resetCargo = CreateUiButton(upgradeResetCard.transform, "ResetCargoUpgrade", new Vector2(-195f, -38f), new Vector2(350f, 44f), new Color(0.42f, 0.28f, 0.2f, 1f), disabledColor);
            AddDebugResourceButton(resetCargo, DebugResourceAction.ResetCargoUpgrade, -1, "자원선 초기화");
            Button resetAll = CreateUiButton(upgradeResetCard.transform, "ResetAllUpgrades", new Vector2(195f, -38f), new Vector2(350f, 44f), new Color(0.58f, 0.22f, 0.18f, 1f), disabledColor);
            AddDebugResourceButton(resetAll, DebugResourceAction.ResetAllUpgrades, -1, "모두 초기화");

            Text message = CreateUiText(root.transform, "DebugMessage", string.Empty, new Vector2(-95f, -485f), new Vector2(620f, 54f), 18, TextAnchor.MiddleLeft, new Color(0.95f, 0.82f, 0.42f, 1f));
            DebugResourceTextView messageView = message.gameObject.AddComponent<DebugResourceTextView>();
            SetEnum(messageView, "_field", (int)DebugResourceTextView.Field.Message);

            Button close = CreateUiButton(root.transform, "CloseDebugResourcePanel", new Vector2(330f, -485f), new Vector2(180f, 54f), new Color(0.28f, 0.3f, 0.36f, 1f), disabledColor);
            AddDebugResourceButton(close, DebugResourceAction.ClosePanel, -1, "닫기");
        }

        /// <summary>
        /// Scene 생성 당시 데이터 참조 여부와 무관하게 런타임 프레젠테이션으로 채워지는 개별 지급 슬롯을 생성한다.
        /// </summary>
        private static void CreateDebugGrantSlot(Transform parent, DebugGrantCategory category, int slotIndex, Vector2 position, Vector2 size, Color buttonColor, Color disabledColor)
        {
            Button button = CreateUiButton(parent, $"GrantSlot_{category}_{slotIndex}", position, size, buttonColor, disabledColor);
            DebugGrantSlotButtonView buttonView = button.gameObject.AddComponent<DebugGrantSlotButtonView>();
            SetEnum(buttonView, "_category", (int)category);
            SetInt(buttonView, "_slotIndex", slotIndex);

            Text label = CreateUiText(button.transform, "Label", string.Empty, Vector2.zero, size - new Vector2(18f, 8f), 18, TextAnchor.MiddleCenter, Color.white);
            DebugGrantSlotTextView textView = label.gameObject.AddComponent<DebugGrantSlotTextView>();
            SetEnum(textView, "_category", (int)category);
            SetInt(textView, "_slotIndex", slotIndex);
        }

        /// <summary>
        /// 디버그 자원 Button에 동작 종류, 데이터 인덱스, 고정 라벨을 연결한다.
        /// </summary>
        private static void AddDebugResourceButton(Button button, DebugResourceAction action, int index, string label)
        {
            DebugResourceButtonView view = button.gameObject.AddComponent<DebugResourceButtonView>();
            SetEnum(view, "_action", (int)action);
            SetInt(view, "_index", index);
            CreateUiText(button.transform, "Label", label, Vector2.zero, button.GetComponent<RectTransform>().sizeDelta - new Vector2(18f, 8f), 19, TextAnchor.MiddleCenter, Color.white);
        }

        /// <summary>
        /// 얼어붙은 특수 화물 선택, 해동 진입, 전리품 전시/창고 교체/판매를 한 패널에 구성한다.
        /// </summary>
        private static void CreateBaseOperationsPanel(Transform canvasTransform)
        {
            Color panelColor = new(0.025f, 0.045f, 0.065f, 0.96f);
            Color cardColor = new(0.055f, 0.085f, 0.11f, 0.98f);
            Color accentColor = new(0.1f, 0.92f, 0.9f, 1f);
            Color buttonColor = new(0.08f, 0.52f, 0.56f, 1f);
            Color destructiveColor = new(0.62f, 0.28f, 0.2f, 1f);
            Color disabledColor = new(0.18f, 0.25f, 0.28f, 1f);

            GameObject root = CreateUiPanel(canvasTransform, "BaseOperations", new Vector2(1f, 0.5f), new Vector2(820f, 920f), new Vector2(-30f, 0f), panelColor, new Vector2(1f, 0.5f));
            CanvasGroup group = root.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            root.AddComponent<BaseOperationsRootView>();
            Outline outline = root.AddComponent<Outline>();
            outline.effectColor = new Color(0.1f, 0.92f, 0.9f, 0.7f);
            outline.effectDistance = new Vector2(2f, -2f);

            CreateUiText(root.transform, "Title", "기지 작업실", new Vector2(0f, 390f), new Vector2(720f, 60f), 36, TextAnchor.MiddleLeft, Color.white);
            Text gold = CreateUiText(root.transform, "Gold", string.Empty, new Vector2(250f, 390f), new Vector2(220f, 52f), 25, TextAnchor.MiddleRight, new Color(0.95f, 0.76f, 0.2f, 1f));
            AddBaseOperationsTextView(gold, BaseOperationsTextField.Gold);

            GameObject frozenCard = CreateUiPanel(root.transform, "FrozenCargoCard", new Vector2(0.5f, 0.5f), new Vector2(720f, 220f), new Vector2(0f, 235f), cardColor);
            CreateUiText(frozenCard.transform, "Label", "해동 대기 화물", new Vector2(-215f, 78f), new Vector2(260f, 34f), 22, TextAnchor.MiddleLeft, accentColor);
            Text frozenText = CreateUiText(frozenCard.transform, "FrozenText", string.Empty, new Vector2(-55f, 18f), new Vector2(580f, 100f), 18, TextAnchor.MiddleLeft, Color.white);
            AddBaseOperationsTextView(frozenText, BaseOperationsTextField.FrozenCargo);
            Button frozenPrev = CreateUiButton(frozenCard.transform, "FrozenPrevious", new Vector2(-260f, -78f), new Vector2(120f, 46f), buttonColor, disabledColor);
            AddBaseOperationsButton(frozenPrev, BaseOperationsAction.FrozenPrevious, "< 이전");
            Button frozenNext = CreateUiButton(frozenCard.transform, "FrozenNext", new Vector2(-125f, -78f), new Vector2(120f, 46f), buttonColor, disabledColor);
            AddBaseOperationsButton(frozenNext, BaseOperationsAction.FrozenNext, "다음 >");
            Button process = CreateUiButton(frozenCard.transform, "ProcessSelected", new Vector2(205f, -78f), new Vector2(260f, 52f), buttonColor, disabledColor);
            AddBaseOperationsButton(process, BaseOperationsAction.ProcessSelected, "선택 화물 해동");

            GameObject displayCard = CreateUiPanel(root.transform, "TrophyDisplayCard", new Vector2(0.5f, 0.5f), new Vector2(720f, 200f), new Vector2(0f, 5f), cardColor);
            CreateUiText(displayCard.transform, "Label", "전리품 전시대", new Vector2(-215f, 72f), new Vector2(260f, 34f), 22, TextAnchor.MiddleLeft, accentColor);
            Text displayText = CreateUiText(displayCard.transform, "DisplayText", string.Empty, new Vector2(-60f, 10f), new Vector2(580f, 95f), 18, TextAnchor.MiddleLeft, Color.white);
            AddBaseOperationsTextView(displayText, BaseOperationsTextField.Display);
            Button typePrev = CreateUiButton(displayCard.transform, "TrophyTypePrevious", new Vector2(-205f, -72f), new Vector2(150f, 44f), buttonColor, disabledColor);
            AddBaseOperationsButton(typePrev, BaseOperationsAction.TrophyTypePrevious, "< 종류");
            Button typeNext = CreateUiButton(displayCard.transform, "TrophyTypeNext", new Vector2(-40f, -72f), new Vector2(150f, 44f), buttonColor, disabledColor);
            AddBaseOperationsButton(typeNext, BaseOperationsAction.TrophyTypeNext, "종류 >");

            GameObject warehouseCard = CreateUiPanel(root.transform, "WarehouseCard", new Vector2(0.5f, 0.5f), new Vector2(720f, 260f), new Vector2(0f, -235f), cardColor);
            CreateUiText(warehouseCard.transform, "Label", "전리품 창고", new Vector2(-200f, 102f), new Vector2(300f, 34f), 22, TextAnchor.MiddleLeft, accentColor);
            Text warehouseText = CreateUiText(warehouseCard.transform, "WarehouseText", string.Empty, new Vector2(-55f, 35f), new Vector2(580f, 100f), 18, TextAnchor.MiddleLeft, Color.white);
            AddBaseOperationsTextView(warehouseText, BaseOperationsTextField.Warehouse);
            Button copyPrev = CreateUiButton(warehouseCard.transform, "WarehousePrevious", new Vector2(-260f, -52f), new Vector2(120f, 44f), buttonColor, disabledColor);
            AddBaseOperationsButton(copyPrev, BaseOperationsAction.WarehousePrevious, "< 이전");
            Button copyNext = CreateUiButton(warehouseCard.transform, "WarehouseNext", new Vector2(-125f, -52f), new Vector2(120f, 44f), buttonColor, disabledColor);
            AddBaseOperationsButton(copyNext, BaseOperationsAction.WarehouseNext, "다음 >");
            Button swap = CreateUiButton(warehouseCard.transform, "SwapDisplay", new Vector2(120f, -52f), new Vector2(190f, 44f), buttonColor, disabledColor);
            AddBaseOperationsButton(swap, BaseOperationsAction.SwapDisplay, "전시품 교체");
            Button sell = CreateUiButton(warehouseCard.transform, "SellWarehouse", new Vector2(240f, -105f), new Vector2(260f, 44f), destructiveColor, disabledColor);
            AddBaseOperationsButton(sell, BaseOperationsAction.SellWarehouse, "선택 전리품 판매");

            CreateUiText(root.transform, "Hint", "전시된 전리품은 탐사가 끝날 때마다 골드를 생산합니다. 손상된 전리품은 생산량과 판매가가 감소합니다.", new Vector2(0f, -410f), new Vector2(720f, 54f), 17, TextAnchor.MiddleLeft, new Color(0.72f, 0.82f, 0.86f, 1f));
        }

        /// <summary>
        /// 특수 화물 패널 Text에 표시 필드 View를 연결한다.
        /// </summary>
        private static void AddBaseOperationsTextView(Text text, BaseOperationsTextField field)
        {
            BaseOperationsTextView view = text.gameObject.AddComponent<BaseOperationsTextView>();
            SetEnum(view, "_field", (int)field);
        }

        /// <summary>
        /// 특수 화물 패널 Button에 동작 View와 고정 라벨을 연결한다.
        /// </summary>
        private static void AddBaseOperationsButton(Button button, BaseOperationsAction action, string label)
        {
            BaseOperationsButtonView view = button.gameObject.AddComponent<BaseOperationsButtonView>();
            SetEnum(view, "_action", (int)action);
            CreateUiText(button.transform, "Label", label, Vector2.zero, button.GetComponent<RectTransform>().sizeDelta - new Vector2(10f, 6f), 16, TextAnchor.MiddleCenter, Color.white);
        }

        /// <summary>
        /// 현재/다음 레벨, 실제 효과, 비용, 구매 버튼을 한 행으로 구성한 업그레이드 카드를 만든다.
        /// </summary>
        private static void CreateUpgradeCard(Transform parent, UpgradeType type, Vector2 position, Color cardColor, Color buttonColor, Color disabledColor)
        {
            GameObject card = CreateUiPanel(parent, $"{type}Card", new Vector2(0.5f, 0.5f), new Vector2(920f, 178f), position, cardColor);

            Text title = CreateUiText(card.transform, "Title", string.Empty, new Vector2(-315f, 55f), new Vector2(280f, 42f), 28, TextAnchor.MiddleLeft, Color.white);
            AddUpgradeCardTextView(title, type, UpgradeCardTextField.Title);
            Text level = CreateUiText(card.transform, "Level", string.Empty, new Vector2(-15f, 55f), new Vector2(300f, 38f), 21, TextAnchor.MiddleLeft, new Color(0.2f, 0.95f, 0.9f, 1f));
            AddUpgradeCardTextView(level, type, UpgradeCardTextField.Level);
            Text effect = CreateUiText(card.transform, "Effect", string.Empty, new Vector2(-155f, 10f), new Vector2(600f, 38f), 20, TextAnchor.MiddleLeft, new Color(0.85f, 0.9f, 0.92f, 1f));
            AddUpgradeCardTextView(effect, type, UpgradeCardTextField.Effect);
            Text cost = CreateUiText(card.transform, "Cost", string.Empty, new Vector2(-155f, -42f), new Vector2(600f, 44f), 18, TextAnchor.MiddleLeft, new Color(0.95f, 0.8f, 0.42f, 1f));
            AddUpgradeCardTextView(cost, type, UpgradeCardTextField.Cost);

            Button button = CreateUiButton(card.transform, "UpgradeButton", new Vector2(330f, 0f), new Vector2(210f, 68f), buttonColor, disabledColor);
            UpgradeButtonView buttonView = button.gameObject.AddComponent<UpgradeButtonView>();
            SetEnum(buttonView, "_type", (int)type);
            Text buttonLabel = CreateUiText(button.transform, "Label", string.Empty, Vector2.zero, new Vector2(195f, 62f), 18, TextAnchor.MiddleCenter, Color.white);
            UpgradeButtonLabelView labelView = buttonLabel.gameObject.AddComponent<UpgradeButtonLabelView>();
            SetEnum(labelView, "_type", (int)type);
        }

        /// <summary>
        /// 업그레이드 카드 Text에 타입/표시 필드를 설정한 View를 붙인다.
        /// </summary>
        private static void AddUpgradeCardTextView(Text text, UpgradeType type, UpgradeCardTextField field)
        {
            UpgradeCardTextView view = text.gameObject.AddComponent<UpgradeCardTextView>();
            SetEnum(view, "_type", (int)type);
            SetEnum(view, "_field", (int)field);
        }

        /// <summary>
        /// 탐험 중에만 보이는 좌상단 게이지, 화물 요약, 하단 알림 HUD를 만든다.
        /// </summary>
        private static void CreateExplorationHud(Transform canvasTransform)
        {
            Color panelColor = new(0.015f, 0.035f, 0.05f, 0.9f);
            GameObject root = new("ExplorationHUD", typeof(RectTransform), typeof(CanvasGroup), typeof(ExplorationHudRootView));
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.SetParent(canvasTransform, false);
            StretchRect(rootRect);
            CanvasGroup group = root.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            GameObject meterPanel = CreateUiPanel(root.transform, "StatusPanel", new Vector2(0f, 1f), new Vector2(470f, 300f), new Vector2(30f, -30f), panelColor, new Vector2(0f, 1f));
            CreateUiText(meterPanel.transform, "HudTitle", "쇄빙선", new Vector2(0f, 118f), new Vector2(410f, 40f), 27, TextAnchor.MiddleLeft, new Color(0.2f, 0.95f, 0.9f, 1f));
            Text state = CreateUiText(meterPanel.transform, "State", string.Empty, new Vector2(0f, 84f), new Vector2(410f, 30f), 16, TextAnchor.MiddleLeft, new Color(0.95f, 0.82f, 0.42f, 1f));
            ExplorationHudTextView stateView = state.gameObject.AddComponent<ExplorationHudTextView>();
            SetEnum(stateView, "_field", (int)ExplorationHudTextField.State);

            CreateHudMeter(meterPanel.transform, "연료", HudMeterType.Fuel, new Vector2(0f, 37f), new Color(0.95f, 0.72f, 0.15f, 1f));
            CreateHudMeter(meterPanel.transform, "선체", HudMeterType.Hull, new Vector2(0f, -31f), new Color(0.85f, 0.24f, 0.25f, 1f));
            CreateHudMeter(meterPanel.transform, "화물", HudMeterType.Cargo, new Vector2(0f, -99f), new Color(0.18f, 0.86f, 0.85f, 1f));

            CreateCargoInventoryPanel(root.transform);

            Button returnButton = CreateUiButton(root.transform, "ReturnButton", Vector2.zero, new Vector2(170f, 64f), new Color(0.72f, 0.34f, 0.18f, 1f), new Color(0.22f, 0.24f, 0.26f, 1f));
            RectTransform returnButtonRect = returnButton.GetComponent<RectTransform>();
            returnButtonRect.anchorMin = new Vector2(0f, 1f);
            returnButtonRect.anchorMax = new Vector2(0f, 1f);
            returnButtonRect.pivot = new Vector2(0f, 1f);
            returnButtonRect.anchoredPosition = new Vector2(545f, -345f);
            returnButton.gameObject.AddComponent<ReturnButtonView>();
            CreateUiText(returnButton.transform, "Label", "귀환", Vector2.zero, new Vector2(150f, 54f), 24, TextAnchor.MiddleCenter, Color.white);

            GameObject messagePanel = CreateUiPanel(root.transform, "MessageToast", new Vector2(0.5f, 0f), new Vector2(980f, 64f), new Vector2(0f, 28f), panelColor, new Vector2(0.5f, 0f));
            Text message = CreateUiText(messagePanel.transform, "Message", string.Empty, Vector2.zero, new Vector2(930f, 50f), 20, TextAnchor.MiddleCenter, new Color(0.95f, 0.88f, 0.65f, 1f));
            ExplorationHudTextView messageView = message.gameObject.AddComponent<ExplorationHudTextView>();
            SetEnum(messageView, "_field", (int)ExplorationHudTextField.Message);
        }

        /// <summary>
        /// 아이콘, 이름, 개수, 종류별 총 무게를 스크롤로 확인하고 아이콘 클릭으로 버리기 메뉴를 열 수 있는 화물 목록을 만든다.
        /// </summary>
        private static void CreateCargoInventoryPanel(Transform parent)
        {
            Color panelColor = new(0.015f, 0.035f, 0.05f, 0.94f);
            Color rowColor = new(0.04f, 0.075f, 0.095f, 0.96f);
            Color accentColor = new(0.2f, 0.95f, 0.9f, 1f);

            GameObject panel = CreateUiPanel(parent, "CargoInventoryPanel", new Vector2(0f, 1f), new Vector2(500f, 390f), new Vector2(30f, -345f), panelColor, new Vector2(0f, 1f));
            CreateUiText(panel.transform, "Title", "런 화물 목록", new Vector2(-140f, 162f), new Vector2(190f, 34f), 21, TextAnchor.MiddleLeft, accentColor);
            CreateUiText(panel.transform, "Hint", "아이콘 클릭: 버리기", new Vector2(132f, 162f), new Vector2(210f, 28f), 15, TextAnchor.MiddleRight, new Color(0.72f, 0.82f, 0.86f, 1f));

            GameObject scrollObject = new("CargoScroll", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask), typeof(ScrollRect));
            RectTransform scrollRectTransform = scrollObject.GetComponent<RectTransform>();
            scrollRectTransform.SetParent(panel.transform, false);
            scrollRectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            scrollRectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            scrollRectTransform.pivot = new Vector2(0.5f, 0.5f);
            scrollRectTransform.anchoredPosition = new Vector2(0f, -15f);
            scrollRectTransform.sizeDelta = new Vector2(460f, 310f);

            Image scrollImage = scrollObject.GetComponent<Image>();
            scrollImage.color = new Color(0.01f, 0.025f, 0.035f, 0.72f);
            scrollImage.raycastTarget = true;
            Mask mask = scrollObject.GetComponent<Mask>();
            mask.showMaskGraphic = true;

            GameObject contentObject = new("Content", typeof(RectTransform), typeof(CargoScrollContentView));
            RectTransform contentRect = contentObject.GetComponent<RectTransform>();
            contentRect.SetParent(scrollObject.transform, false);
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, CARGO_HUD_SLOT_COUNT * 70f);

            ScrollRect scrollRect = scrollObject.GetComponent<ScrollRect>();
            scrollRect.viewport = scrollRectTransform;
            scrollRect.content = contentRect;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 32f;

            for (int slot = 0; slot < CARGO_HUD_SLOT_COUNT; slot++)
            {
                CreateCargoItemSlot(contentObject.transform, slot, -slot * 70f, rowColor);
            }
        }

        /// <summary>
        /// 화물 프레젠테이션 한 슬롯을 각자 같은 GameObject 데이터만 소비하는 배경/아이콘/텍스트 View로 구성한다.
        /// </summary>
        private static void CreateCargoItemSlot(Transform parent, int slotIndex, float yPosition, Color rowColor)
        {
            GameObject row = CreateUiPanel(parent, $"CargoSlot_{slotIndex}", new Vector2(0.5f, 1f), new Vector2(430f, 64f), new Vector2(0f, yPosition), rowColor, new Vector2(0.5f, 1f));
            CargoItemSlotBackgroundView backgroundView = row.AddComponent<CargoItemSlotBackgroundView>();
            SetInt(backgroundView, "_slotIndex", slotIndex);

            Button iconButton = CreateUiButton(row.transform, "Icon", new Vector2(-180f, 0f), new Vector2(52f, 52f), Color.white, new Color(0.22f, 0.24f, 0.26f, 1f));
            CargoItemSlotIconView iconView = iconButton.gameObject.AddComponent<CargoItemSlotIconView>();
            SetInt(iconView, "_slotIndex", slotIndex);

            Text name = CreateUiText(row.transform, "Name", string.Empty, new Vector2(-67f, 12f), new Vector2(155f, 28f), 18, TextAnchor.MiddleLeft, Color.white);
            CargoItemSlotTextView nameView = name.gameObject.AddComponent<CargoItemSlotTextView>();
            SetInt(nameView, "_slotIndex", slotIndex);
            SetEnum(nameView, "_field", (int)CargoItemSlotTextView.Field.Name);

            Text amount = CreateUiText(row.transform, "Amount", string.Empty, new Vector2(88f, 12f), new Vector2(90f, 28f), 17, TextAnchor.MiddleRight, new Color(0.82f, 0.92f, 0.94f, 1f));
            CargoItemSlotTextView amountView = amount.gameObject.AddComponent<CargoItemSlotTextView>();
            SetInt(amountView, "_slotIndex", slotIndex);
            SetEnum(amountView, "_field", (int)CargoItemSlotTextView.Field.Amount);

            Text weight = CreateUiText(row.transform, "Weight", string.Empty, new Vector2(88f, -15f), new Vector2(90f, 26f), 16, TextAnchor.MiddleRight, new Color(0.35f, 0.9f, 0.86f, 1f));
            CargoItemSlotTextView weightView = weight.gameObject.AddComponent<CargoItemSlotTextView>();
            SetInt(weightView, "_slotIndex", slotIndex);
            SetEnum(weightView, "_field", (int)CargoItemSlotTextView.Field.TotalWeight);
        }

        /// <summary>
        /// 라벨, 배경, Fill Image, 숫자 Text로 구성된 읽기 쉬운 HUD 게이지를 만든다.
        /// </summary>
        private static void CreateHudMeter(Transform parent, string label, HudMeterType type, Vector2 position, Color fillColor)
        {
            CreateUiText(parent, $"{label}Label", label, position + new Vector2(-155f, 18f), new Vector2(100f, 28f), 18, TextAnchor.MiddleLeft, new Color(0.72f, 0.86f, 0.88f, 1f));
            GameObject background = CreateUiPanel(parent, $"{label}Bar", new Vector2(0.5f, 0.5f), new Vector2(300f, 24f), position + new Vector2(40f, 18f), new Color(0.08f, 0.12f, 0.15f, 1f));
            GameObject fillObject = new("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(HudMeterFillView));
            RectTransform fillRect = fillObject.GetComponent<RectTransform>();
            fillRect.SetParent(background.transform, false);
            StretchRect(fillRect);
            Image fill = fillObject.GetComponent<Image>();
            fill.color = fillColor;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 1f;
            fill.raycastTarget = false;
            HudMeterFillView fillView = fillObject.GetComponent<HudMeterFillView>();
            SetEnum(fillView, "_meterType", (int)type);

            Text value = CreateUiText(parent, $"{label}Value", string.Empty, position + new Vector2(40f, -11f), new Vector2(300f, 28f), 17, TextAnchor.MiddleRight, Color.white);
            HudMeterTextView valueView = value.gameObject.AddComponent<HudMeterTextView>();
            SetEnum(valueView, "_meterType", (int)type);
        }

        /// <summary>
        /// 탐험 중 귀환 버튼을 눌렀을 때 실수 귀환을 방지하는 확인 팝업을 생성한다.
        /// </summary>
        private static void CreateReturnConfirmationOverlay(Transform canvasTransform)
        {
            GameObject root = new("ReturnConfirmation", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup), typeof(ReturnConfirmationRootView));
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.SetParent(canvasTransform, false);
            StretchRect(rootRect);

            Image dimmer = root.GetComponent<Image>();
            dimmer.color = new Color(0f, 0f, 0f, 0.72f);
            dimmer.raycastTarget = true;

            CanvasGroup group = root.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            GameObject panel = CreateUiPanel(root.transform, "Dialog", new Vector2(0.5f, 0.5f), new Vector2(650f, 300f), Vector2.zero, new Color(0.025f, 0.055f, 0.075f, 1f));
            Outline outline = panel.AddComponent<Outline>();
            outline.effectColor = new Color(0.1f, 0.92f, 0.9f, 0.85f);
            outline.effectDistance = new Vector2(3f, -3f);

            CreateUiText(panel.transform, "Title", "기지로 귀환하시겠습니까?", new Vector2(0f, 88f), new Vector2(560f, 54f), 30, TextAnchor.MiddleCenter, Color.white);
            CreateUiText(panel.transform, "Description", "확인을 누르면 즉시 기지로 복귀하며, 이번 탐사에서 획득한 화물이 기지 창고에 정산됩니다.", new Vector2(0f, 28f), new Vector2(540f, 70f), 19, TextAnchor.MiddleCenter, new Color(0.82f, 0.9f, 0.92f, 1f));

            Button cancel = CreateUiButton(panel.transform, "CancelReturn", new Vector2(-135f, -82f), new Vector2(220f, 62f), new Color(0.22f, 0.28f, 0.31f, 1f), new Color(0.16f, 0.18f, 0.2f, 1f));
            ReturnConfirmationButtonView cancelView = cancel.gameObject.AddComponent<ReturnConfirmationButtonView>();
            SetEnum(cancelView, "_action", (int)ReturnConfirmationAction.Cancel);
            CreateUiText(cancel.transform, "Label", "취소", Vector2.zero, new Vector2(200f, 54f), 23, TextAnchor.MiddleCenter, Color.white);

            Button confirm = CreateUiButton(panel.transform, "ConfirmReturn", new Vector2(135f, -82f), new Vector2(220f, 62f), new Color(0.72f, 0.34f, 0.18f, 1f), new Color(0.3f, 0.18f, 0.14f, 1f));
            ReturnConfirmationButtonView confirmView = confirm.gameObject.AddComponent<ReturnConfirmationButtonView>();
            SetEnum(confirmView, "_action", (int)ReturnConfirmationAction.Confirm);
            CreateUiText(confirm.transform, "Label", "확인", Vector2.zero, new Vector2(200f, 54f), 23, TextAnchor.MiddleCenter, Color.white);
        }

        /// <summary>
        /// 화물 아이콘 클릭 후 1개/10개/전부 버리기를 선택하고 실수 입력을 막는 모달 팝업을 생성한다.
        /// </summary>
        private static void CreateCargoDropOverlay(Transform canvasTransform)
        {
            GameObject root = new("CargoDropMenu", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup), typeof(CargoDropMenuRootView));
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.SetParent(canvasTransform, false);
            StretchRect(rootRect);

            Image dimmer = root.GetComponent<Image>();
            dimmer.color = new Color(0f, 0f, 0f, 0.62f);
            dimmer.raycastTarget = true;
            CanvasGroup group = root.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            GameObject panel = CreateUiPanel(root.transform, "Dialog", new Vector2(0.5f, 0.5f), new Vector2(700f, 330f), Vector2.zero, new Color(0.025f, 0.055f, 0.075f, 1f));
            Outline outline = panel.AddComponent<Outline>();
            outline.effectColor = new Color(0.1f, 0.92f, 0.9f, 0.85f);
            outline.effectDistance = new Vector2(3f, -3f);

            Text title = CreateUiText(panel.transform, "Title", string.Empty, new Vector2(0f, 102f), new Vector2(610f, 52f), 29, TextAnchor.MiddleCenter, Color.white);
            CargoDropMenuTextView titleView = title.gameObject.AddComponent<CargoDropMenuTextView>();
            SetEnum(titleView, "_field", (int)CargoDropMenuTextView.Field.Title);
            Text detail = CreateUiText(panel.transform, "Detail", string.Empty, new Vector2(0f, 52f), new Vector2(610f, 42f), 19, TextAnchor.MiddleCenter, new Color(0.78f, 0.9f, 0.92f, 1f));
            CargoDropMenuTextView detailView = detail.gameObject.AddComponent<CargoDropMenuTextView>();
            SetEnum(detailView, "_field", (int)CargoDropMenuTextView.Field.Detail);
            CreateUiText(panel.transform, "Warning", "버린 화물은 이번 런에서 즉시 사라집니다.", new Vector2(0f, 8f), new Vector2(610f, 34f), 17, TextAnchor.MiddleCenter, new Color(0.95f, 0.72f, 0.34f, 1f));

            CreateCargoDropButton(panel.transform, CargoDropAction.DropOne, new Vector2(-240f, -82f), "1개 버리기", new Color(0.55f, 0.28f, 0.2f, 1f));
            CreateCargoDropButton(panel.transform, CargoDropAction.DropTen, new Vector2(-80f, -82f), "10개 버리기", new Color(0.62f, 0.3f, 0.2f, 1f));
            CreateCargoDropButton(panel.transform, CargoDropAction.DropAll, new Vector2(80f, -82f), "전부 버리기", new Color(0.72f, 0.25f, 0.2f, 1f));
            CreateCargoDropButton(panel.transform, CargoDropAction.Cancel, new Vector2(240f, -82f), "취소", new Color(0.22f, 0.28f, 0.31f, 1f));
        }

        /// <summary>
        /// 화물 버리기 팝업용 버튼을 생성하고 동작 종류를 연결한다.
        /// </summary>
        private static void CreateCargoDropButton(Transform parent, CargoDropAction action, Vector2 position, string label, Color color)
        {
            Button button = CreateUiButton(parent, action.ToString(), position, new Vector2(145f, 58f), color, new Color(0.18f, 0.2f, 0.22f, 1f));
            CargoDropMenuButtonView view = button.gameObject.AddComponent<CargoDropMenuButtonView>();
            SetEnum(view, "_action", (int)action);
            CreateUiText(button.transform, "Label", label, Vector2.zero, new Vector2(132f, 48f), 19, TextAnchor.MiddleCenter, Color.white);
        }

        /// <summary>
        /// 기지에서 특수 화물을 마우스로 해동/드릴 처리하는 전체 화면 작업 오버레이를 생성한다.
        /// </summary>
        private static void CreateProcessingOverlay(Transform canvasTransform, Sprite iceSprite, GameObject fireParticlePrefab)
        {
            GameObject root = new("ProcessingOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup), typeof(ProcessingRootView));
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.SetParent(canvasTransform, false);
            StretchRect(rootRect);
            Image background = root.GetComponent<Image>();
            background.color = new Color(0.005f, 0.015f, 0.025f, 0.97f);
            background.raycastTarget = true;
            CanvasGroup group = root.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            Text title = CreateUiText(root.transform, "Title", string.Empty, new Vector2(-180f, 445f), new Vector2(1120f, 70f), 38, TextAnchor.MiddleLeft, new Color(0.2f, 0.95f, 0.9f, 1f));
            AddProcessingTextView(title, ProcessingTextField.Title);
            Text instruction = CreateUiText(root.transform, "Instruction", string.Empty, new Vector2(-70f, 385f), new Vector2(1340f, 62f), 20, TextAnchor.MiddleLeft, new Color(0.88f, 0.9f, 0.92f, 1f));
            AddProcessingTextView(instruction, ProcessingTextField.Instruction);

            GameObject workArea = new("WorkArea", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(ProcessingGridView));
            ProcessingGridView processingGridView = workArea.GetComponent<ProcessingGridView>();
            SetReference(processingGridView, "_iceSprite", iceSprite);
            SetReference(processingGridView, "_fireParticlePrefab", fireParticlePrefab);
            RectTransform workRect = workArea.GetComponent<RectTransform>();
            workRect.SetParent(root.transform, false);
            workRect.anchorMin = new Vector2(0.5f, 0.5f);
            workRect.anchorMax = new Vector2(0.5f, 0.5f);
            workRect.pivot = new Vector2(0.5f, 0.5f);
            workRect.anchoredPosition = new Vector2(0f, 5f);
            workRect.sizeDelta = new Vector2(1120f, 650f);
            Image workBackground = workArea.GetComponent<Image>();
            workBackground.color = new Color(0.05f, 0.08f, 0.1f, 1f);
            workBackground.raycastTarget = true;
            Outline workOutline = workArea.AddComponent<Outline>();
            workOutline.effectColor = new Color(0.1f, 0.92f, 0.9f, 0.8f);
            workOutline.effectDistance = new Vector2(3f, -3f);

            Text progress = CreateUiText(root.transform, "Progress", string.Empty, new Vector2(-300f, -365f), new Vector2(560f, 54f), 24, TextAnchor.MiddleLeft, Color.white);
            AddProcessingTextView(progress, ProcessingTextField.Progress);
            Text quality = CreateUiText(root.transform, "Quality", string.Empty, new Vector2(285f, -365f), new Vector2(560f, 54f), 24, TextAnchor.MiddleRight, new Color(0.95f, 0.76f, 0.2f, 1f));
            AddProcessingTextView(quality, ProcessingTextField.Quality);

            Button cancel = CreateUiButton(root.transform, "CancelWork", new Vector2(750f, 445f), new Vector2(230f, 58f), new Color(0.48f, 0.22f, 0.2f, 1f), new Color(0.2f, 0.2f, 0.2f, 1f));
            cancel.gameObject.AddComponent<ProcessingCancelButtonView>();
            CreateUiText(cancel.transform, "Label", "작업 취소", Vector2.zero, new Vector2(215f, 50f), 18, TextAnchor.MiddleCenter, Color.white);
        }

        /// <summary>
        /// 작업 오버레이 Text에 표시 필드 View를 연결한다.
        /// </summary>
        private static void AddProcessingTextView(Text text, ProcessingTextField field)
        {
            ProcessingTextView view = text.gameObject.AddComponent<ProcessingTextView>();
            SetEnum(view, "_field", (int)field);
        }

        /// <summary>
        /// 우상단 원형 레이더와 제목을 만들고 탐험 중에만 보이도록 구성한다.
        /// </summary>
        private static void CreateRadar(Transform canvasTransform, Sprite radarBackgroundSprite, RadarConfig radarConfig)
        {
            GameObject radarRoot = new("Radar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup), typeof(RadarViewModel), typeof(RadarView), typeof(RadarVisibilityView));
            RectTransform radarRect = radarRoot.GetComponent<RectTransform>();
            radarRect.SetParent(canvasTransform, false);
            radarRect.anchorMin = new Vector2(1f, 1f);
            radarRect.anchorMax = new Vector2(1f, 1f);
            radarRect.pivot = new Vector2(1f, 1f);
            radarRect.anchoredPosition = new Vector2(-35f, -55f);
            radarRect.sizeDelta = new Vector2(270f, 270f);

            Image radarBackground = radarRoot.GetComponent<Image>();
            radarBackground.sprite = radarBackgroundSprite;
            radarBackground.preserveAspect = true;
            radarBackground.color = new Color(0.01f, 0.025f, 0.035f, 0.92f);
            radarBackground.raycastTarget = false;
            Outline outline = radarRoot.AddComponent<Outline>();
            outline.effectColor = new Color(0.1f, 0.95f, 0.9f, 0.9f);
            outline.effectDistance = new Vector2(3f, -3f);

            CanvasGroup group = radarRoot.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            RadarViewModel radarViewModel = radarRoot.GetComponent<RadarViewModel>();
            SetReference(radarViewModel, "_config", radarConfig);

            CreateUiText(radarRoot.transform, "RadarTitle", "레이더", new Vector2(0f, 168f), new Vector2(240f, 32f), 20, TextAnchor.MiddleCenter, new Color(0.2f, 0.95f, 0.9f, 1f));
            CreateUiText(radarRoot.transform, "ResourceLegend", "자원", new Vector2(-88f, -158f), new Vector2(72f, 26f), 14, TextAnchor.MiddleCenter, radarConfig != null ? radarConfig.ResourceBlipColor : Color.yellow);
            CreateUiText(radarRoot.transform, "GiantResourceLegend", "거대 자원", new Vector2(0f, -158f), new Vector2(90f, 26f), 14, TextAnchor.MiddleCenter, radarConfig != null ? radarConfig.GiantResourceBlipColor : Color.magenta);
            CreateUiText(radarRoot.transform, "TrophyLegend", "전리품", new Vector2(88f, -158f), new Vector2(72f, 26f), 14, TextAnchor.MiddleCenter, radarConfig != null ? radarConfig.TrophyBlipColor : Color.cyan);
        }

        /// <summary>
        /// 지정 부모 아래에 Image 기반 패널을 생성하고 RectTransform 배치를 설정한다.
        /// </summary>
        private static GameObject CreateUiPanel(Transform parent, string name, Vector2 anchor, Vector2 size, Vector2 position, Color color, Vector2? pivot = null)
        {
            GameObject panel = new(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = panel.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return panel;
        }

        /// <summary>
        /// 지정 위치/크기의 고대비 legacy UI Text를 생성한다.
        /// </summary>
        private static Text CreateUiText(Transform parent, string name, string value, Vector2 anchoredPosition, Vector2 size, int fontSize, TextAnchor alignment, Color color)
        {
            GameObject textObject = new(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            Text text = textObject.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>
        /// Image + Button과 상태별 색상을 가진 클릭 가능한 UI Button을 생성한다.
        /// </summary>
        private static Button CreateUiButton(Transform parent, string name, Vector2 position, Vector2 size, Color normalColor, Color disabledColor)
        {
            GameObject buttonObject = new(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Image image = buttonObject.GetComponent<Image>();
            image.color = normalColor;
            Button button = buttonObject.GetComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = normalColor;
            colors.highlightedColor = Color.Lerp(normalColor, Color.white, 0.18f);
            colors.pressedColor = Color.Lerp(normalColor, Color.black, 0.18f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = disabledColor;
            colors.colorMultiplier = 1f;
            button.colors = colors;
            button.targetGraphic = image;
            return button;
        }

        /// <summary>
        /// RectTransform을 부모 전체 영역에 맞춰 늘린다.
        /// </summary>
        private static void StretchRect(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// 첫 저장 후 다시 연 Scene에서 핵심 에셋/컴포넌트 참조를 한 번 더 연결해 Import/Script Reload 타이밍에 의한 참조 유실을 복구한다.
        /// </summary>
        private static void RepairCriticalSceneReferences(
            Scene scene,
            Sprite squareSprite,
            Sprite circleSprite,
            RunConfig runConfig,
            IceWorldGenerationConfig worldConfig,
            FeedbackConfig feedbackConfig,
            UpgradeCatalog upgradeCatalog,
            FuelConfig fuelConfig,
            BreakerConfig breakerConfig,
            CargoConfig cargoConfig,
            RadarConfig radarConfig,
            SpecialCargoCatalog specialCargoCatalog,
            SpecialDiscoveryConfig specialDiscoveryConfig,
            BaseProcessingConfig baseProcessingConfig,
            GameObject fireParticlePrefab,
            GameObject iceBreakParticlePrefab)
        {
            SetReference(FindSceneComponent<RunManager>(scene), "_config", runConfig);
            PocKeyboardCommands keyboardCommands = FindSceneComponent<PocKeyboardCommands>(scene);
            SetReference(keyboardCommands, "_worldConfig", worldConfig);
            SetReference(keyboardCommands, "_specialCargoCatalog", specialCargoCatalog);
            SetReference(FindSceneComponent<UpgradeService>(scene), "_catalog", upgradeCatalog);
            SetReference(FindSceneComponent<TrophyIncomeService>(scene), "_catalog", specialCargoCatalog);
            SetReference(FindSceneComponent<CameraRigController>(scene), "_config", feedbackConfig);
            SetReference(FindSceneComponent<CameraShakeFeedback>(scene), "_config", feedbackConfig);
            SetReference(FindSceneComponent<IceBreakParticleFeedback>(scene), "_particlePrefab", iceBreakParticlePrefab);
            ProcessingGridView processingGridView = FindSceneComponent<ProcessingGridView>(scene);
            SetReference(processingGridView, "_iceSprite", squareSprite);
            SetReference(processingGridView, "_fireParticlePrefab", fireParticlePrefab);

            BaseMenuViewModel baseMenu = FindSceneComponent<BaseMenuViewModel>(scene);
            SetReference(baseMenu, "_upgradeCatalog", upgradeCatalog);
            SetReference(baseMenu, "_worldConfig", worldConfig);
            SetReference(baseMenu, "_fuelConfig", fuelConfig);
            SetReference(baseMenu, "_breakerConfig", breakerConfig);
            SetReference(baseMenu, "_cargoConfig", cargoConfig);
            BaseOperationsViewModel baseOperations = FindSceneComponent<BaseOperationsViewModel>(scene);
            SetReference(baseOperations, "_catalog", specialCargoCatalog);
            BaseProcessingViewModel processing = FindSceneComponent<BaseProcessingViewModel>(scene);
            SetReference(processing, "_catalog", specialCargoCatalog);
            SetReference(processing, "_config", baseProcessingConfig);
            ExplorationHudViewModel exploration = FindSceneComponent<ExplorationHudViewModel>(scene);
            SetReference(exploration, "_worldConfig", worldConfig);
            SetReference(exploration, "_specialCargoCatalog", specialCargoCatalog);
            CargoHudViewModel cargoHud = FindSceneComponent<CargoHudViewModel>(scene);
            SetReference(cargoHud, "_worldConfig", worldConfig);
            SetReference(cargoHud, "_specialCargoCatalog", specialCargoCatalog);
            CargoDropViewModel cargoDrop = FindSceneComponent<CargoDropViewModel>(scene);
            SetReference(cargoDrop, "_worldConfig", worldConfig);
            SetReference(cargoDrop, "_specialCargoCatalog", specialCargoCatalog);
            DebugResourceViewModel debugResources = FindSceneComponent<DebugResourceViewModel>(scene);
            SetReference(debugResources, "_worldConfig", worldConfig);
            SetReference(debugResources, "_specialCargoCatalog", specialCargoCatalog);
            SetReference(FindSceneComponent<RadarViewModel>(scene), "_config", radarConfig);

            IceWorldGenerator worldGenerator = FindSceneComponent<IceWorldGenerator>(scene);
            SetReference(worldGenerator, "_config", worldConfig);
            SetReference(worldGenerator, "_largeIceSprite", squareSprite);
            SetReference(worldGenerator, "_specialPickupSprite", circleSprite);
            SetReference(worldGenerator, "_specialCargoCatalog", specialCargoCatalog);
            SetReference(worldGenerator, "_specialDiscoveryConfig", specialDiscoveryConfig);
            SetReference(worldGenerator, "_grid", worldGenerator != null ? worldGenerator.GetComponent<Grid>() : null);

            ResourcePickupPool pickupPool = FindSceneComponent<ResourcePickupPool>(scene);
            SetReference(pickupPool, "_cargoConfig", cargoConfig);
            SetReference(pickupPool, "_pickupSprite", circleSprite);

            RepairRootSprite(scene, "IcebreakerShip", squareSprite, 0);
            RepairRootSprite(scene, "CargoShip", squareSprite, 0);
            RepairRootSprite(scene, "ReturnZone", circleSprite, 1);
        }

        /// <summary>
        /// 지정 루트의 SpriteRenderer와 런타임 대체 컴포넌트를 함께 보정한다.
        /// </summary>
        private static void RepairRootSprite(Scene scene, string rootName, Sprite sprite, int fallbackShape)
        {
            GameObject root = FindSceneRoot(scene, rootName);
            if (root == null)
            {
                throw new InvalidOperationException($"Generated scene repair failed: root '{rootName}' is missing.");
            }

            SpriteRenderer renderer = root.GetComponent<SpriteRenderer>();
            if (renderer == null)
            {
                throw new InvalidOperationException($"Generated scene repair failed: '{rootName}' SpriteRenderer is missing.");
            }

            renderer.sprite = sprite;
            EditorUtility.SetDirty(renderer);

            PocSpriteRendererFallback fallback = root.GetComponent<PocSpriteRendererFallback>();
            if (fallback == null)
            {
                fallback = root.AddComponent<PocSpriteRendererFallback>();
            }

            SetReference(fallback, "_renderer", renderer);
            SetEnum(fallback, "_shape", fallbackShape);

            if (rootName == "IcebreakerShip" || rootName == "CargoShip")
            {
                RunVisualVisibility visibility = root.GetComponent<RunVisualVisibility>();
                if (visibility == null)
                {
                    visibility = root.AddComponent<RunVisualVisibility>();
                }

                SetReference(visibility, "_renderer", renderer);
            }
        }

        /// <summary>
        /// 씬 루트 배열에서 이름이 일치하는 GameObject를 찾아 Editor 생성/검증에서만 사용한다.
        /// </summary>
        private static GameObject FindSceneRoot(Scene scene, string rootName)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == rootName)
                {
                    return roots[i];
                }
            }

            return null;
        }

        /// <summary>
        /// 영구 Sprite가 저장되지 못한 경우에도 런타임 대체 컴포넌트가 존재하는지 확인한다.
        /// </summary>
        private static void ValidateVisualSceneState(Scene scene)
        {
            ValidateRootSpriteOrFallback(scene, "IcebreakerShip");
            ValidateRootSpriteOrFallback(scene, "CargoShip");
            ValidateRootSpriteOrFallback(scene, "ReturnZone");

            if (FindSceneRoot(scene, "IcebreakerShip")?.GetComponent<RunVisualVisibility>() == null ||
                FindSceneRoot(scene, "CargoShip")?.GetComponent<RunVisualVisibility>() == null)
            {
                throw new InvalidOperationException("Generated scene validation failed: ship RunVisualVisibility component is missing.");
            }

            IceWorldGenerator generator = FindSceneComponent<IceWorldGenerator>(scene);
            if (generator == null)
            {
                throw new InvalidOperationException("Generated scene validation failed: IceWorldGenerator is missing.");
            }

            ResourcePickupPool pickupPool = FindSceneComponent<ResourcePickupPool>(scene);
            if (pickupPool == null)
            {
                throw new InvalidOperationException("Generated scene validation failed: ResourcePickupPool is missing.");
            }

            if (FindSceneComponent<EventSystem>(scene) == null)
            {
                throw new InvalidOperationException("Generated scene validation failed: EventSystem is missing.");
            }

            if (FindSceneComponent<BaseOperationsRootView>(scene) == null || FindSceneComponent<ProcessingGridView>(scene) == null)
            {
                throw new InvalidOperationException("Generated scene validation failed: POC 2/3 base operations UI is incomplete.");
            }

            if (FindSceneComponent<IceBreakParticleFeedback>(scene) == null)
            {
                throw new InvalidOperationException("Generated scene validation failed: IceBreakParticleFeedback is missing.");
            }

            if (FindSceneComponent<DebugResourceRootView>(scene) == null || FindSceneComponent<DebugResourceViewModel>(scene) == null)
            {
                throw new InvalidOperationException("Generated scene validation failed: debug resource UI is incomplete.");
            }

            if (FindSceneComponent<CargoHudViewModel>(scene) == null || FindSceneComponent<CargoItemSlotIconView>(scene) == null || FindSceneComponent<CargoDropMenuRootView>(scene) == null)
            {
                throw new InvalidOperationException("Generated scene validation failed: cargo inventory/drop UI is incomplete.");
            }
        }

        /// <summary>
        /// SpriteRenderer가 비어 있더라도 런타임 대체 컴포넌트가 있으면 플레이 가능한 상태로 인정한다.
        /// </summary>
        private static void ValidateRootSpriteOrFallback(Scene scene, string rootName)
        {
            GameObject root = FindSceneRoot(scene, rootName);
            SpriteRenderer renderer = root != null ? root.GetComponent<SpriteRenderer>() : null;
            PocSpriteRendererFallback fallback = root != null ? root.GetComponent<PocSpriteRendererFallback>() : null;
            if (root == null || renderer == null || (renderer.sprite == null && fallback == null))
            {
                throw new InvalidOperationException($"Generated scene validation failed: '{rootName}' has no renderable Sprite path.");
            }

            if (renderer.sprite == null)
            {
                Debug.LogWarning($"[Icebreaker POC] '{rootName}' persistent Sprite is missing. Runtime visual fallback will be used.");
            }
        }

        /// <summary>
        /// 씬 저장 직후 핵심 SO 참조가 실제 직렬화 상태에도 남아 있는지 검증하고 실패하면 생성 자체를 오류로 처리한다.
        /// </summary>
        private static void ValidateCriticalSceneReferences(Scene scene, RunConfig runConfig, IceWorldGenerationConfig worldConfig, FeedbackConfig feedbackConfig, UpgradeCatalog upgradeCatalog, FuelConfig fuelConfig, BreakerConfig breakerConfig, CargoConfig cargoConfig, RadarConfig radarConfig, SpecialCargoCatalog specialCargoCatalog, SpecialDiscoveryConfig specialDiscoveryConfig, BaseProcessingConfig baseProcessingConfig, GameObject fireParticlePrefab, GameObject iceBreakParticlePrefab, Sprite iceSprite)
        {
            ValidateSerializedReference(FindSceneComponent<RunManager>(scene), "_config", runConfig, "RunManager.RunConfig");
            ValidateSerializedReference(FindSceneComponent<PocKeyboardCommands>(scene), "_worldConfig", worldConfig, "PocKeyboardCommands.WorldConfig");
            ValidateSerializedReference(FindSceneComponent<PocKeyboardCommands>(scene), "_specialCargoCatalog", specialCargoCatalog, "PocKeyboardCommands.SpecialCargoCatalog");
            ValidateSerializedReference(FindSceneComponent<BaseMenuViewModel>(scene), "_upgradeCatalog", upgradeCatalog, "BaseMenuViewModel.UpgradeCatalog");
            ValidateSerializedReference(FindSceneComponent<BaseMenuViewModel>(scene), "_worldConfig", worldConfig, "BaseMenuViewModel.WorldConfig");
            ValidateSerializedReference(FindSceneComponent<BaseMenuViewModel>(scene), "_fuelConfig", fuelConfig, "BaseMenuViewModel.FuelConfig");
            ValidateSerializedReference(FindSceneComponent<BaseMenuViewModel>(scene), "_breakerConfig", breakerConfig, "BaseMenuViewModel.BreakerConfig");
            ValidateSerializedReference(FindSceneComponent<BaseMenuViewModel>(scene), "_cargoConfig", cargoConfig, "BaseMenuViewModel.CargoConfig");
            ValidateSerializedReference(FindSceneComponent<ExplorationHudViewModel>(scene), "_worldConfig", worldConfig, "ExplorationHudViewModel.WorldConfig");
            ValidateSerializedReference(FindSceneComponent<ExplorationHudViewModel>(scene), "_specialCargoCatalog", specialCargoCatalog, "ExplorationHudViewModel.SpecialCargoCatalog");
            ValidateSerializedReference(FindSceneComponent<CargoHudViewModel>(scene), "_worldConfig", worldConfig, "CargoHudViewModel.WorldConfig");
            ValidateSerializedReference(FindSceneComponent<CargoHudViewModel>(scene), "_specialCargoCatalog", specialCargoCatalog, "CargoHudViewModel.SpecialCargoCatalog");
            ValidateSerializedReference(FindSceneComponent<CargoDropViewModel>(scene), "_worldConfig", worldConfig, "CargoDropViewModel.WorldConfig");
            ValidateSerializedReference(FindSceneComponent<CargoDropViewModel>(scene), "_specialCargoCatalog", specialCargoCatalog, "CargoDropViewModel.SpecialCargoCatalog");
            ValidateSerializedReference(FindSceneComponent<DebugResourceViewModel>(scene), "_worldConfig", worldConfig, "DebugResourceViewModel.WorldConfig");
            ValidateSerializedReference(FindSceneComponent<DebugResourceViewModel>(scene), "_specialCargoCatalog", specialCargoCatalog, "DebugResourceViewModel.SpecialCargoCatalog");
            ValidateSerializedReference(FindSceneComponent<RadarViewModel>(scene), "_config", radarConfig, "RadarViewModel.RadarConfig");
            ValidateSerializedReference(FindSceneComponent<BaseOperationsViewModel>(scene), "_catalog", specialCargoCatalog, "BaseOperationsViewModel.SpecialCargoCatalog");
            ValidateSerializedReference(FindSceneComponent<BaseProcessingViewModel>(scene), "_catalog", specialCargoCatalog, "BaseProcessingViewModel.SpecialCargoCatalog");
            ValidateSerializedReference(FindSceneComponent<BaseProcessingViewModel>(scene), "_config", baseProcessingConfig, "BaseProcessingViewModel.BaseProcessingConfig");
            ValidateSerializedReference(FindSceneComponent<TrophyIncomeService>(scene), "_catalog", specialCargoCatalog, "TrophyIncomeService.SpecialCargoCatalog");
            ValidateSerializedReference(FindSceneComponent<UpgradeService>(scene), "_catalog", upgradeCatalog, "UpgradeService.UpgradeCatalog");
            ValidateSerializedReference(FindSceneComponent<CameraRigController>(scene), "_config", feedbackConfig, "CameraRigController.FeedbackConfig");
            ValidateSerializedReference(FindSceneComponent<CameraShakeFeedback>(scene), "_config", feedbackConfig, "CameraShakeFeedback.FeedbackConfig");
            ValidateSerializedReference(FindSceneComponent<IceBreakParticleFeedback>(scene), "_particlePrefab", iceBreakParticlePrefab, "IceBreakParticleFeedback.Prefab");
            ValidateSerializedReference(FindSceneComponent<ProcessingGridView>(scene), "_iceSprite", iceSprite, "ProcessingGridView.IceSprite");
            ValidateSerializedReference(FindSceneComponent<ProcessingGridView>(scene), "_fireParticlePrefab", fireParticlePrefab, "ProcessingGridView.FireParticlePrefab");
            ValidateSerializedReference(FindSceneComponent<IceWorldGenerator>(scene), "_config", worldConfig, "IceWorldGenerator.WorldConfig");
            ValidateSerializedReference(FindSceneComponent<IceWorldGenerator>(scene), "_specialCargoCatalog", specialCargoCatalog, "IceWorldGenerator.SpecialCargoCatalog");
            ValidateSerializedReference(FindSceneComponent<IceWorldGenerator>(scene), "_specialDiscoveryConfig", specialDiscoveryConfig, "IceWorldGenerator.SpecialDiscoveryConfig");
            ValidateSerializedReference(FindSceneComponent<ResourcePickupPool>(scene), "_cargoConfig", cargoConfig, "ResourcePickupPool.CargoConfig");
        }

        /// <summary>
        /// 씬 루트에서 타입 컴포넌트를 순회 검색해 Editor 검증에만 사용한다.
        /// </summary>
        private static T FindSceneComponent<T>(Scene scene) where T : Component
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                T component = roots[i].GetComponentInChildren<T>(true);
                if (component != null)
                {
                    return component;
                }
            }

            return null;
        }

        /// <summary>
        /// 지정 SerializedObject 참조가 예상 에셋과 일치하는지 검사한다.
        /// </summary>
        private static void ValidateSerializedReference(UnityEngine.Object target, string propertyName, UnityEngine.Object expected, string label)
        {
            if (target == null)
            {
                throw new InvalidOperationException($"Generated scene validation failed: {label} owner component is missing.");
            }

            SerializedObject serialized = new(target);
            serialized.Update();
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null || property.objectReferenceValue != expected)
            {
                throw new InvalidOperationException($"Generated scene validation failed: {label} reference was not persisted.");
            }
        }

        /// <summary>
        /// 생성한 POC 씬을 Build Settings 첫 항목에 추가하거나 기존 항목을 유지한다.
        /// </summary>
        private static void EnsureSceneInBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.All(scene => scene.path != scenePath))
            {
                scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }

        /// <summary>
        /// DOTween 타입 존재 여부를 reflection으로 확인하고 선택된 빌드 타깃 그룹에 define을 추가한다.
        /// </summary>
        private static void EnableDotweenIntegrationIfInstalled(bool showDialog)
        {
            bool installed = AppDomain.CurrentDomain.GetAssemblies().Any(assembly => assembly.GetType("DG.Tweening.DOTween") != null);
            if (!installed)
            {
                if (showDialog)
                {
                    EditorUtility.DisplayDialog("쇄빙선 POC", "DOTween이 현재 프로젝트에서 감지되지 않았습니다. POC는 내장 폴백 연출로 동작합니다.", "확인");
                }

                return;
            }

            BuildTargetGroup group = BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget);
            NamedBuildTarget namedTarget = NamedBuildTarget.FromBuildTargetGroup(group);
            string current = PlayerSettings.GetScriptingDefineSymbols(namedTarget);
            HashSet<string> defines = new(current.Split(';').Where(value => !string.IsNullOrWhiteSpace(value)));
            if (defines.Add(DOTWEEN_DEFINE))
            {
                PlayerSettings.SetScriptingDefineSymbols(namedTarget, string.Join(";", defines));
                Debug.Log("[쇄빙선 POC] DOTween을 감지해 ICEBREAKER_DOTWEEN define을 추가했습니다.");
            }
            else if (showDialog)
            {
                EditorUtility.DisplayDialog("쇄빙선 POC", "DOTween 통합이 이미 활성화되어 있습니다.", "확인");
            }
        }

        /// <summary>
        /// 지정 경로의 ScriptableObject를 가져오거나 새로 생성한다.
        /// </summary>
        private static T GetOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        /// <summary>
        /// UnityEngine.Object의 private SerializeField 참조를 SerializedObject로 안전하게 설정한다.
        /// </summary>
        private static void SetReference(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target), $"Cannot set {propertyName} on a null target.");
            }

            SerializedObject serialized = new(target);
            serialized.Update();
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                throw new InvalidOperationException($"Serialized property '{propertyName}' was not found on {target.GetType().Name}.");
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
            if (target is Component component && component.gameObject.scene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(component.gameObject.scene);
            }
        }

        /// <summary>
        /// private SerializeField enum 값을 SerializedObject로 설정한다.
        /// </summary>
        private static void SetEnum(UnityEngine.Object target, string propertyName, int enumIndex)
        {
            SerializedObject serialized = new(target);
            serialized.Update();
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                throw new InvalidOperationException($"Serialized enum property '{propertyName}' was not found on {target.GetType().Name}.");
            }

            property.enumValueIndex = enumIndex;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
            if (target is Component component && component.gameObject.scene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(component.gameObject.scene);
            }
        }

        /// <summary>
        /// private SerializeField float 값을 SerializedObject로 설정한다.
        /// </summary>
        private static void SetFloat(UnityEngine.Object target, string propertyName, float value)
        {
            SerializedObject serialized = new(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property != null)
            {
                property.floatValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(target);
            }
        }

        /// <summary>
        /// private SerializeField int 값을 SerializedObject로 설정한다.
        /// </summary>
        private static void SetInt(UnityEngine.Object target, string propertyName, int value)
        {
            SerializedObject serialized = new(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property != null)
            {
                property.intValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(target);
            }
        }

        /// <summary>
        /// private SerializeField Vector2 값을 SerializedObject로 설정한다.
        /// </summary>
        private static void SetVector2(UnityEngine.Object target, string propertyName, Vector2 value)
        {
            SerializedObject serialized = new(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property != null)
            {
                property.vector2Value = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(target);
            }
        }
    }
}
#endif
