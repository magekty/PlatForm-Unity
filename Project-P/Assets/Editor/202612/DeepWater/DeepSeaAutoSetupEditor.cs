#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DeepSeaRoguelike
{
    public static class DeepSeaAutoSetupEditor
    {
        private const string DataFolder = "Assets/Data";
        private const string SpriteFolder = "Assets/Data/GeneratedSprites";
        private const string PrefabRootFolder = "Assets/Prefabs";
        private const string WorldPrefabFolder = "Assets/Prefabs/World";

        [MenuItem("DeepSeaRoguelike/자동 세팅 실행 (2~4단계 데이터·프리팹·씬 일괄 생성)")]
        public static void RunFullAutoSetup()
        {
            EnsureFolders();

            // 1. Create persistent 2D primitive sprites (Square, Circle, Triangle, Capsule)
            Sprite sqSprite = CreateAndImportSprite("Sprite_Square", ShapeType.Square);
            Sprite cirSprite = CreateAndImportSprite("Sprite_Circle", ShapeType.Circle);
            Sprite triSprite = CreateAndImportSprite("Sprite_Triangle", ShapeType.Triangle);
            Sprite capSprite = CreateAndImportSprite("Sprite_Capsule", ShapeType.Capsule);

            // 2. Create 5 SubmarineDataSO & 3 PilotDataSO assets
            SubmarineDataSO[] subDatas = CreateSubmarineDataAssets();
            PilotDataSO[] pilotDatas = CreatePilotDataAssets();

            // 3. Create World Prefabs (Treasures, Hazards, MarineLife, Props)
            GameObject treasurePearl = CreateTreasurePrefab("Treasure_Pearl", cirSprite, new Color(1f, 0.98f, 0.77f, 1f), 0.7f, "진주 조개", 3.5f, 70);
            GameObject treasureSilver = CreateTreasurePrefab("Treasure_SilverChest", sqSprite, new Color(0.50f, 0.87f, 0.92f, 1f), 0.9f, "침몰선 은괴 상자", 12.0f, 200);
            GameObject treasureAbyss = CreateTreasurePrefab("Treasure_AbyssCore", triSprite, new Color(1f, 0.84f, 0.31f, 1f), 1.1f, "심연의 황금 코어", 24.0f, 480);

            GameObject hazardMine = CreateMinePrefab(cirSprite, triSprite);
            GameObject hazardCurrent = CreateCurrentZonePrefab(sqSprite, triSprite);
            GameObject hazardPredator = CreatePredatorPrefab(capSprite, triSprite, cirSprite);

            GameObject fishSchool = CreateFishSchoolPrefab(triSprite);
            GameObject jellyfish = CreateJellyfishPrefab(cirSprite, capSprite);

            GameObject propRock = CreateRockPropPrefab(cirSprite);
            GameObject propSeaweed = CreateSeaweedPropPrefab(capSprite);

            // 4. Create Submarine_Base & 5 Prefab Variants
            GameObject[] subVariants = CreateSubmarinePrefabs(capSprite, sqSprite, triSprite, subDatas, pilotDatas);

            // 5. Wire up Active Scene (OceanWorldManager, Main Camera, Player Submarine)
            SetupSceneObjects(
                subVariants[0],
                propRock,
                propSeaweed,
                treasurePearl,
                fishSchool,
                treasureSilver,
                jellyfish,
                hazardCurrent,
                treasureAbyss,
                hazardMine,
                hazardPredator
            );

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "자동 세팅 완료",
                "2~4단계 데이터 에셋(8종), 월드 프리팹(10종), 잠수정 프리팹 변형(5종), 씬 연결(OceanWorldGenerator, Main Camera, 잠수정)이 모두 자동 생성되었습니다!",
                "확인"
            );
        }

        private static void EnsureFolders()
        {
            CreateFolderIfNeeded("Assets", "Data");
            CreateFolderIfNeeded("Assets/Data", "GeneratedSprites");
            CreateFolderIfNeeded("Assets", "Prefabs");
            CreateFolderIfNeeded("Assets/Prefabs", "World");
        }

        private static void CreateFolderIfNeeded(string parent, string folderName)
        {
            string fullPath = parent + "/" + folderName;
            if (!AssetDatabase.IsValidFolder(fullPath))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }

        #region 1. Persistent Sprite Generation

        private enum ShapeType { Square, Circle, Triangle, Capsule }

        private static Sprite CreateAndImportSprite(string fileName, ShapeType shape)
        {
            string assetPath = SpriteFolder + "/" + fileName + ".png";
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color clear = new Color(1f, 1f, 1f, 0f);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool inside = false;
                    if (shape == ShapeType.Square)
                    {
                        inside = true;
                    }
                    else if (shape == ShapeType.Circle)
                    {
                        inside = Vector2.Distance(new Vector2(x, y), center) <= size * 0.48f;
                    }
                    else if (shape == ShapeType.Triangle)
                    {
                        float progressY = (float)y / (size - 1);
                        float halfW = (1f - progressY) * (size * 0.5f);
                        inside = Mathf.Abs(x - center.x) <= halfW;
                    }
                    else if (shape == ShapeType.Capsule)
                    {
                        float r = size * 0.28f;
                        Vector2 topC = new Vector2(center.x, size - r - 2f);
                        Vector2 botC = new Vector2(center.x, r + 2f);
                        bool inBody = (y >= botC.y && y <= topC.y) && (Mathf.Abs(x - center.x) <= r);
                        bool inTop = Vector2.Distance(new Vector2(x, y), topC) <= r;
                        bool inBot = Vector2.Distance(new Vector2(x, y), botC) <= r;
                        inside = inBody || inTop || inBot;
                    }

                    tex.SetPixel(x, y, inside ? Color.white : clear);
                }
            }

            tex.Apply();
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = 64f;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        #endregion

        #region 2. ScriptableObject Assets

        private static SubmarineDataSO[] CreateSubmarineDataAssets()
        {
            var specs = new[]
            {
                new { File = "SubData_01", Name = "노틸러스 MK-1", Color = new Color(0.95f, 0.72f, 0.02f, 1f), Thrust = 22f, Speed = 8.5f, Oxy = 100f, Hp = 100f, Cargo = 35f, Depth = 150f, Light = 1.0f },
                new { File = "SubData_02", Name = "다트 피쉬", Color = new Color(0.16f, 0.71f, 0.96f, 1f), Thrust = 30f, Speed = 12.0f, Oxy = 85f, Hp = 75f, Cargo = 22f, Depth = 130f, Light = 1.1f },
                new { File = "SubData_03", Name = "아틀라스 바지", Color = new Color(1.00f, 0.44f, 0.26f, 1f), Thrust = 26f, Speed = 6.5f, Oxy = 115f, Hp = 130f, Cargo = 70f, Depth = 180f, Light = 1.0f },
                new { File = "SubData_04", Name = "어비스 워커", Color = new Color(0.36f, 0.42f, 0.75f, 1f), Thrust = 20f, Speed = 7.5f, Oxy = 140f, Hp = 160f, Cargo = 45f, Depth = 320f, Light = 1.5f },
                new { File = "SubData_05", Name = "루미나 스카우트", Color = new Color(0.15f, 0.65f, 0.60f, 1f), Thrust = 25f, Speed = 10.0f, Oxy = 125f, Hp = 90f, Cargo = 40f, Depth = 230f, Light = 1.8f }
            };

            SubmarineDataSO[] results = new SubmarineDataSO[specs.Length];
            for (int i = 0; i < specs.Length; i++)
            {
                string path = DataFolder + "/" + specs[i].File + ".asset";
                SubmarineDataSO asset = AssetDatabase.LoadAssetAtPath<SubmarineDataSO>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<SubmarineDataSO>();
                    AssetDatabase.CreateAsset(asset, path);
                }

                SerializedObject so = new SerializedObject(asset);
                SetString(so, "submarineName", specs[i].Name);
                SetColor(so, "bodyColor", specs[i].Color);
                SetFloat(so, "thrustForce", specs[i].Thrust);
                SetFloat(so, "maxSpeed", specs[i].Speed);
                SetFloat(so, "maxOxygen", specs[i].Oxy);
                SetFloat(so, "maxDurability", specs[i].Hp);
                SetFloat(so, "maxCargoWeight", specs[i].Cargo);
                SetFloat(so, "safeMaxDepth", specs[i].Depth);
                SetFloat(so, "headlightScale", specs[i].Light);
                so.ApplyModifiedPropertiesWithoutUndo();

                EditorUtility.SetDirty(asset);
                results[i] = asset;
            }

            return results;
        }

        private static PilotDataSO[] CreatePilotDataAssets()
        {
            var specs = new[]
            {
                new { File = "PilotData_01", Name = "기관사 한스", OxySave = 0.10f, WeightRed = 0.30f, GoldBonus = 0.05f, SonarRed = 0.05f },
                new { File = "PilotData_02", Name = "해양학자 세라", OxySave = 0.25f, WeightRed = 0.05f, GoldBonus = 0.10f, SonarRed = 0.35f },
                new { File = "PilotData_03", Name = "유물 사냥꾼 잭", OxySave = 0.00f, WeightRed = 0.15f, GoldBonus = 0.35f, SonarRed = 0.15f }
            };

            PilotDataSO[] results = new PilotDataSO[specs.Length];
            for (int i = 0; i < specs.Length; i++)
            {
                string path = DataFolder + "/" + specs[i].File + ".asset";
                PilotDataSO asset = AssetDatabase.LoadAssetAtPath<PilotDataSO>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<PilotDataSO>();
                    AssetDatabase.CreateAsset(asset, path);
                }

                SerializedObject so = new SerializedObject(asset);
                SetString(so, "pilotName", specs[i].Name);
                SetFloat(so, "oxygenSavePercent", specs[i].OxySave);
                SetFloat(so, "weightPenaltyReducePercent", specs[i].WeightRed);
                SetFloat(so, "goldBonusPercent", specs[i].GoldBonus);
                SetFloat(so, "sonarCooldownReducePercent", specs[i].SonarRed);
                so.ApplyModifiedPropertiesWithoutUndo();

                EditorUtility.SetDirty(asset);
                results[i] = asset;
            }

            return results;
        }

        #endregion

        #region 3. World Prefabs

        private static GameObject CreateTreasurePrefab(string prefabName, Sprite sprite, Color tint, float scale, string itemName, float weight, int gold)
        {
            GameObject root = new GameObject(prefabName);
            CircleCollider2D col = root.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.55f * scale;

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = Vector3.one * scale;
            SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = tint;
            sr.sortingOrder = 1;

            TreasureItem item = root.AddComponent<TreasureItem>();
            SerializedObject so = new SerializedObject(item);
            SetString(so, "treasureName", itemName);
            SetFloat(so, "weight", weight);
            SetInt(so, "goldValue", gold);
            so.ApplyModifiedPropertiesWithoutUndo();

            return SaveAndDestroyTemp(root, WorldPrefabFolder + "/" + prefabName + ".prefab");
        }

        private static GameObject CreateMinePrefab(Sprite cirSprite, Sprite triSprite)
        {
            GameObject root = new GameObject("Hazard_Mine");
            CircleCollider2D col = root.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.6f;

            CreateChildSprite(root.transform, "Body", cirSprite, new Color(0.22f, 0.28f, 0.31f, 1f), Vector3.zero, Vector3.one, 0f, 2);
            float[] angles = { 0f, 90f, 180f, 270f };
            for (int i = 0; i < angles.Length; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, 0f, angles[i]) * Vector3.up * 0.52f;
                CreateChildSprite(root.transform, "Spike_" + i, triSprite, new Color(0.94f, 0.33f, 0.31f, 1f), dir, new Vector3(0.25f, 0.35f, 1f), angles[i], 2);
            }

            HazardObstacle hazard = root.AddComponent<HazardObstacle>();
            SerializedObject so = new SerializedObject(hazard);
            SetEnum(so, "hazardType", (int)HazardType.Mine);
            SetFloat(so, "mineDamage", 28f);
            SetFloat(so, "mineKnockbackImpulse", 14f);
            so.ApplyModifiedPropertiesWithoutUndo();

            return SaveAndDestroyTemp(root, WorldPrefabFolder + "/Hazard_Mine.prefab");
        }

        private static GameObject CreateCurrentZonePrefab(Sprite sqSprite, Sprite triSprite)
        {
            GameObject root = new GameObject("Hazard_CurrentZone");
            BoxCollider2D col = root.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(9f, 4.5f);

            CreateChildSprite(root.transform, "ZoneBg", sqSprite, new Color(0.16f, 0.71f, 0.96f, 0.16f), Vector3.zero, new Vector3(9f, 4.5f, 1f), 0f, -1);
            for (int i = -1; i <= 1; i++)
            {
                CreateChildSprite(root.transform, "Arrow_" + (i + 2), triSprite, new Color(0.5f, 0.9f, 1f, 0.35f), new Vector3(i * 2.4f, 0f, 0f), new Vector3(0.6f, 0.8f, 1f), -90f, 0);
            }

            HazardObstacle hazard = root.AddComponent<HazardObstacle>();
            SerializedObject so = new SerializedObject(hazard);
            SetEnum(so, "hazardType", (int)HazardType.CurrentZone);
            SerializedProperty dirProp = so.FindProperty("currentDirection");
            if (dirProp != null) dirProp.vector2Value = Vector2.right;
            SetFloat(so, "currentForce", 18f);
            so.ApplyModifiedPropertiesWithoutUndo();

            return SaveAndDestroyTemp(root, WorldPrefabFolder + "/Hazard_CurrentZone.prefab");
        }

        private static GameObject CreatePredatorPrefab(Sprite capSprite, Sprite triSprite, Sprite cirSprite)
        {
            GameObject root = new GameObject("Hazard_Predator");
            CapsuleCollider2D col = root.AddComponent<CapsuleCollider2D>();
            col.isTrigger = false;
            col.direction = CapsuleDirection2D.Horizontal;
            col.size = new Vector2(1.8f, 0.9f);

            CreateChildSprite(root.transform, "Body", capSprite, new Color(0.68f, 0.08f, 0.34f, 1f), Vector3.zero, new Vector3(0.9f, 1.8f, 1f), -90f, 2);
            CreateChildSprite(root.transform, "Tail", triSprite, new Color(0.55f, 0.05f, 0.25f, 1f), new Vector3(-1.05f, 0f, 0f), new Vector3(0.6f, 0.8f, 1f), -90f, 2);
            CreateChildSprite(root.transform, "Eye", cirSprite, new Color(1f, 0.93f, 0.35f, 1f), new Vector3(0.55f, 0.15f, 0f), new Vector3(0.2f, 0.2f, 1f), 0f, 3);

            HazardObstacle hazard = root.AddComponent<HazardObstacle>();
            SerializedObject so = new SerializedObject(hazard);
            SetEnum(so, "hazardType", (int)HazardType.Predator);
            SetFloat(so, "detectionRadius", 11.5f);
            SetFloat(so, "chaseSpeed", 5.4f);
            SetFloat(so, "predatorBiteDamage", 18f);
            so.ApplyModifiedPropertiesWithoutUndo();

            return SaveAndDestroyTemp(root, WorldPrefabFolder + "/Hazard_Predator.prefab");
        }

        private static GameObject CreateFishSchoolPrefab(Sprite triSprite)
        {
            GameObject root = new GameObject("MarineLife_FishSchool");
            CircleCollider2D col = root.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 1.4f;

            Vector2[] offsets =
            {
                new Vector2(-0.6f, 0.3f),
                new Vector2(0.1f, 0.45f),
                new Vector2(0.7f, 0.15f),
                new Vector2(-0.4f, -0.25f),
                new Vector2(0.3f, -0.35f),
                new Vector2(-0.85f, -0.05f)
            };

            for (int i = 0; i < offsets.Length; i++)
            {
                CreateChildSprite(root.transform, "Fish_" + (i + 1), triSprite, new Color(0.30f, 0.82f, 0.88f, 0.92f), offsets[i], new Vector3(0.3f, 0.45f, 1f), -90f, 2);
            }

            MarineLife life = root.AddComponent<MarineLife>();
            SerializedObject so = new SerializedObject(life);
            SetEnum(so, "lifeType", (int)LifeType.FishSchool);
            SetFloat(so, "patrolDistance", 6.0f);
            SetFloat(so, "detectRadius", 5.5f);
            so.ApplyModifiedPropertiesWithoutUndo();

            return SaveAndDestroyTemp(root, WorldPrefabFolder + "/MarineLife_FishSchool.prefab");
        }

        private static GameObject CreateJellyfishPrefab(Sprite cirSprite, Sprite capSprite)
        {
            GameObject root = new GameObject("MarineLife_Jellyfish");
            CircleCollider2D col = root.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.85f;

            CreateChildSprite(root.transform, "Bell", cirSprite, new Color(0.81f, 0.58f, 0.85f, 0.78f), new Vector3(0f, 0.2f, 0f), new Vector3(1.1f, 0.75f, 1f), 0f, 2);
            for (int i = -1; i <= 1; i++)
            {
                CreateChildSprite(root.transform, "Tentacle_" + (i + 2), capSprite, new Color(0.81f, 0.58f, 0.85f, 0.55f), new Vector3(i * 0.25f, -0.35f, 0f), new Vector3(0.12f, 0.7f, 1f), 0f, 1);
            }

            MarineLife life = root.AddComponent<MarineLife>();
            SerializedObject so = new SerializedObject(life);
            SetEnum(so, "lifeType", (int)LifeType.Jellyfish);
            SetFloat(so, "slowDuration", 2.0f);
            SetFloat(so, "slowSpeedMultiplier", 0.45f);
            so.ApplyModifiedPropertiesWithoutUndo();

            return SaveAndDestroyTemp(root, WorldPrefabFolder + "/MarineLife_Jellyfish.prefab");
        }

        private static GameObject CreateRockPropPrefab(Sprite cirSprite)
        {
            GameObject root = new GameObject("Prop_Rock");
            CircleCollider2D col = root.AddComponent<CircleCollider2D>();
            col.isTrigger = false;
            col.radius = 0.48f;

            CreateChildSprite(root.transform, "RockVisual", cirSprite, new Color(0.16f, 0.22f, 0.30f, 1f), Vector3.zero, new Vector3(1.1f, 0.85f, 1f), 15f, -1);
            return SaveAndDestroyTemp(root, WorldPrefabFolder + "/Prop_Rock.prefab");
        }

        private static GameObject CreateSeaweedPropPrefab(Sprite capSprite)
        {
            GameObject root = new GameObject("Prop_Seaweed");
            CreateChildSprite(root.transform, "Blade", capSprite, new Color(0.15f, 0.65f, 0.60f, 0.88f), new Vector3(0f, 1.2f, 0f), new Vector3(0.32f, 2.4f, 1f), 0f, -1);
            return SaveAndDestroyTemp(root, WorldPrefabFolder + "/Prop_Seaweed.prefab");
        }

        #endregion

        #region 4. Submarine Base & 5 Prefab Variants

        private static GameObject[] CreateSubmarinePrefabs(
            Sprite capSprite,
            Sprite sqSprite,
            Sprite triSprite,
            SubmarineDataSO[] subDatas,
            PilotDataSO[] pilotDatas)
        {
            GameObject baseObj = new GameObject("Submarine_Base");

            Rigidbody2D rb = baseObj.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.linearDamping = 1.2f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            CapsuleCollider2D col = baseObj.AddComponent<CapsuleCollider2D>();
            col.isTrigger = false;
            col.direction = CapsuleDirection2D.Horizontal;
            col.size = new Vector2(2.2f, 1.05f);

            Color defaultColor = subDatas[0].bodyColor;
            CreateChildSprite(baseObj.transform, "Hull_Body", capSprite, defaultColor, Vector3.zero, new Vector3(1.05f, 2.2f, 1f), -90f, 3);
            CreateChildSprite(baseObj.transform, "Conning_Tower", sqSprite, defaultColor, new Vector3(0.05f, 0.52f, 0f), new Vector3(0.65f, 0.42f, 1f), 0f, 3);
            CreateChildSprite(baseObj.transform, "Tail_Fin", triSprite, defaultColor, new Vector3(-1.18f, 0f, 0f), new Vector3(0.62f, 0.68f, 1f), -90f, 3);
            GameObject coneObj = CreateChildSprite(baseObj.transform, "Headlight_Cone", triSprite, new Color(1f, 0.92f, 0.35f, 0.26f), new Vector3(2.3f, 0f, 0f), new Vector3(2.8f, 2.2f, 1f), -90f, 1);

            SubmarineController subCtrl = baseObj.AddComponent<SubmarineController>();
            SerializedObject ctrlSo = new SerializedObject(subCtrl);
            SetObjectRef(ctrlSo, "submarineData", subDatas[0]);
            SetObjectRef(ctrlSo, "pilotData", pilotDatas[0]);
            SetObjectArray(ctrlSo, "submarineRoster", subDatas);
            SetObjectArray(ctrlSo, "pilotRoster", pilotDatas);
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            SubmarineSonarLight sonarLight = baseObj.AddComponent<SubmarineSonarLight>();
            SerializedObject sonarSo = new SerializedObject(sonarLight);
            SetObjectRef(sonarSo, "submarineController", subCtrl);
            SetObjectRef(sonarSo, "submarineData", subDatas[0]);
            SetObjectRef(sonarSo, "headlightTransform", coneObj.transform);
            SetObjectArray(sonarSo, "submarineRoster", subDatas);
            sonarSo.ApplyModifiedPropertiesWithoutUndo();

            SubmarineFeedback feedback = baseObj.AddComponent<SubmarineFeedback>();
            SerializedObject fbSo = new SerializedObject(feedback);
            SetObjectRef(fbSo, "submarineController", subCtrl);
            SetObjectRef(fbSo, "submarineData", subDatas[0]);
            SetObjectRef(fbSo, "tiltTargetTransform", baseObj.transform);
            SetObjectArray(fbSo, "submarineRoster", subDatas);
            fbSo.ApplyModifiedPropertiesWithoutUndo();

            string basePath = PrefabRootFolder + "/Submarine_Base.prefab";
            GameObject basePrefab = SaveAndDestroyTemp(baseObj, basePath);

            GameObject[] variants = new GameObject[subDatas.Length];
            for (int i = 0; i < subDatas.Length; i++)
            {
                string variantPath = PrefabRootFolder + "/Submarine_0" + (i + 1) + ".prefab";
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
                instance.name = "Submarine_0" + (i + 1);

                SubmarineController vCtrl = instance.GetComponent<SubmarineController>();
                if (vCtrl != null)
                {
                    SerializedObject s1 = new SerializedObject(vCtrl);
                    SetObjectRef(s1, "submarineData", subDatas[i]);
                    s1.ApplyModifiedPropertiesWithoutUndo();
                }

                SubmarineSonarLight vSonar = instance.GetComponent<SubmarineSonarLight>();
                if (vSonar != null)
                {
                    SerializedObject s2 = new SerializedObject(vSonar);
                    SetObjectRef(s2, "submarineData", subDatas[i]);
                    s2.ApplyModifiedPropertiesWithoutUndo();
                }

                SubmarineFeedback vFb = instance.GetComponent<SubmarineFeedback>();
                if (vFb != null)
                {
                    SerializedObject s3 = new SerializedObject(vFb);
                    SetObjectRef(s3, "submarineData", subDatas[i]);
                    s3.ApplyModifiedPropertiesWithoutUndo();
                }

                variants[i] = SaveAndDestroyTemp(instance, variantPath);
            }

            return variants;
        }

        #endregion

        #region 5. Scene Wiring

        private static void SetupSceneObjects(
            GameObject playerSubPrefab,
            GameObject propRock,
            GameObject propSeaweed,
            GameObject treasurePearl,
            GameObject fishSchool,
            GameObject treasureSilver,
            GameObject jellyfish,
            GameObject hazardCurrent,
            GameObject treasureAbyss,
            GameObject hazardMine,
            GameObject hazardPredator)
        {
            // 5-1. Spawn or reuse Player Submarine at (0, 0, 0)
            SubmarineController existingSub = Object.FindFirstObjectByType<SubmarineController>();
            GameObject sceneSubObj;
            if (existingSub != null)
            {
                sceneSubObj = existingSub.gameObject;
                sceneSubObj.transform.position = Vector3.zero;
            }
            else
            {
                sceneSubObj = (GameObject)PrefabUtility.InstantiatePrefab(playerSubPrefab);
                sceneSubObj.name = "PlayerSubmarine";
                sceneSubObj.transform.position = Vector3.zero;
            }

            // 5-2. Setup OceanWorldManager & OceanWorldGenerator
            OceanWorldGenerator worldGen = Object.FindFirstObjectByType<OceanWorldGenerator>();
            if (worldGen == null)
            {
                GameObject mgrObj = new GameObject("OceanWorldManager");
                mgrObj.transform.position = Vector3.zero;
                worldGen = mgrObj.AddComponent<OceanWorldGenerator>();
            }

            SerializedObject wgSo = new SerializedObject(worldGen);
            SetObjectRef(wgSo, "rockPropPrefab", propRock);
            SetObjectRef(wgSo, "seaweedPropPrefab", propSeaweed);
            SetObjectArray(wgSo, "shallowTreasurePrefabs", new Object[] { treasurePearl });
            SetObjectRef(wgSo, "fishSchoolPrefab", fishSchool);
            SetObjectArray(wgSo, "midTreasurePrefabs", new Object[] { treasureSilver });
            SetObjectRef(wgSo, "jellyfishPrefab", jellyfish);
            SetObjectRef(wgSo, "currentZonePrefab", hazardCurrent);
            SetObjectArray(wgSo, "deepTreasurePrefabs", new Object[] { treasureAbyss });
            SetObjectRef(wgSo, "minePrefab", hazardMine);
            SetObjectRef(wgSo, "predatorPrefab", hazardPredator);
            wgSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(worldGen);

            // 5-3. Setup Main Camera with OceanCameraController
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                mainCam = Object.FindFirstObjectByType<Camera>();
            }

            if (mainCam != null)
            {
                OceanCameraController camCtrl = mainCam.GetComponent<OceanCameraController>();
                if (camCtrl == null)
                {
                    camCtrl = mainCam.gameObject.AddComponent<OceanCameraController>();
                }

                SerializedObject camSo = new SerializedObject(camCtrl);
                SetObjectRef(camSo, "targetTransform", sceneSubObj.transform);
                camSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(camCtrl);
            }
        }

        #endregion

        #region Helpers

        private static GameObject CreateChildSprite(
            Transform parent,
            string name,
            Sprite sprite,
            Color color,
            Vector3 localPos,
            Vector3 localScale,
            float rotZ,
            int sortingOrder)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.transform.localPosition = localPos;
            child.transform.localScale = localScale;
            child.transform.localRotation = Quaternion.Euler(0f, 0f, rotZ);

            SpriteRenderer sr = child.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            return child;
        }

        private static GameObject SaveAndDestroyTemp(GameObject obj, string path)
        {
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(obj, path);
            Object.DestroyImmediate(obj);
            return saved;
        }

        private static void SetString(SerializedObject so, string propName, string val)
        {
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) p.stringValue = val;
        }

        private static void SetFloat(SerializedObject so, string propName, float val)
        {
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) p.floatValue = val;
        }

        private static void SetInt(SerializedObject so, string propName, int val)
        {
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) p.intValue = val;
        }

        private static void SetEnum(SerializedObject so, string propName, int val)
        {
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) p.enumValueIndex = val;
        }

        private static void SetColor(SerializedObject so, string propName, Color val)
        {
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) p.colorValue = val;
        }

        private static void SetObjectRef(SerializedObject so, string propName, Object val)
        {
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) p.objectReferenceValue = val;
        }

        private static void SetObjectArray(SerializedObject so, string propName, Object[] items)
        {
            SerializedProperty p = so.FindProperty(propName);
            if (p == null || !p.isArray) return;
            p.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                p.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }

        #endregion
    }
}
#endif
