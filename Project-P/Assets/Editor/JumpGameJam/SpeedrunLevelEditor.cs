#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public static class SpeedrunLevelEditor
{
    private const string SpriteFolder = "Assets/GeneratedSprites";
    private const string SpriteAssetPath = "Assets/GeneratedSprites/WhiteSquare.png";
    private const float CornerSafeMargin = 6.0f;

    [MenuItem("Tools/Generate 90-Degree Speedrun Level")]
    public static void GenerateSpeedrunLevel()
    {
        EnsureTagExists("Ground");
        EnsureTagExists("Enemy");
        EnsureTagExists("Goal");

        // 1. 기존 오브젝트 중복 생성 원천 차단
        DestroyExistingByName("GameSystemRoot");
        DestroyExistingByName("LevelRoot");
        DestroyExistingByName("Player");
        DestroyExistingByName("BackgroundRoot");

        // 2. GameSystemRoot 생성 및 매니저 부착
        GameObject gameSystemRoot = new GameObject("GameSystemRoot");
        LevelDesignManager levelDesign = gameSystemRoot.AddComponent<LevelDesignManager>();
        SpeedrunGameManager gameManager = gameSystemRoot.AddComponent<SpeedrunGameManager>();
        SpeedrunDebugOverlay debugOverlay = gameSystemRoot.AddComponent<SpeedrunDebugOverlay>();

        if (levelDesign == null || gameManager == null || debugOverlay == null)
        {
            Object.DestroyImmediate(gameSystemRoot);
            EditorUtility.DisplayDialog(
                "스크립트 폴더 위치 오류",
                "런타임 스크립트(LevelDesignManager, PlayerRotatorController, DimensionGameplaySystems, SpeedrunGameManager, SpeedrunDebugOverlay)가 'Editor' 폴더 안에 있습니다." +
                "위 5개 파일은 'Assets/Scripts/' 폴더로 이동하고," +
                "'SpeedrunUIBuilder.cs'와 'SpeedrunLevelEditor.cs' 2개만 'Assets/Editor/' 폴더에 남겨주세요.",
                "확인"
            );
            return;
        }

        Sprite whiteSprite = GetOrCreateWhiteSquareSprite();
        if (whiteSprite == null)
        {
            Debug.LogError("[SpeedrunLevelEditor] WhiteSquare.png 스프라이트 에셋 생성에 실패했습니다.");
            return;
        }

        // 3. Main Camera 설정 및 4개 배경 레이어 슬롯 조립
        Camera mainCam = Camera.main;
        if (mainCam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            mainCam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
        }

        mainCam.orthographic = true;
        mainCam.orthographicSize = levelDesign.baseOrthoSize;
        mainCam.transform.position = new Vector3(0f, 1.5f, -10f);
        mainCam.transform.rotation = Quaternion.identity;

        SpeedrunCameraController camController = mainCam.GetComponent<SpeedrunCameraController>();
        if (camController == null)
        {
            camController = mainCam.gameObject.AddComponent<SpeedrunCameraController>();
        }

        GameObject bgRoot = new GameObject("BackgroundRoot");
        bgRoot.transform.SetParent(mainCam.transform, false);
        bgRoot.transform.localPosition = new Vector3(0f, 0f, 20f);

        Color[] layerColors = new Color[]
        {
            new Color(0.07f, 0.10f, 0.19f, 1f), // 0°: 짙은 남색
            new Color(0.16f, 0.08f, 0.24f, 1f), // 90°: 보라색
            new Color(0.06f, 0.18f, 0.21f, 1f), // 180°: 청록색
            new Color(0.22f, 0.09f, 0.11f, 1f)  // 270°: 적갈색
        };

        SpriteRenderer[] bgRenderers = new SpriteRenderer[4];
        for (int i = 0; i < 4; i++)
        {
            GameObject layerObj = new GameObject($"BackgroundLayer_{i * 90}deg");
            layerObj.transform.SetParent(bgRoot.transform, false);
            layerObj.transform.localPosition = Vector3.zero;
            layerObj.transform.localScale = new Vector3(80f, 80f, 1f);

            SpriteRenderer sr = layerObj.AddComponent<SpriteRenderer>();
            sr.sprite = whiteSprite;
            sr.color = new Color(layerColors[i].r, layerColors[i].g, layerColors[i].b, i == 0 ? 1f : 0f);
            sr.sortingOrder = -10;
            bgRenderers[i] = sr;
        }
        camController.backgroundLayers = bgRenderers;
        camController.rotationStepColors = layerColors;

        // 4. LevelRoot 및 확장형 수학적 모듈 청크 생성 (2배 길이 코스)
        GameObject levelRootObj = new GameObject("LevelRoot");
        levelRootObj.transform.position = Vector3.zero;
        levelRootObj.transform.rotation = Quaternion.identity;

        BuildProceduralLevel(levelRootObj.transform, levelDesign, whiteSprite);

        // 5. Player 생성 및 물리/컨트롤러 연결
        GameObject playerObj = new GameObject("Player");
        playerObj.transform.position = new Vector3(0f, 1.5f, 0f);
        playerObj.transform.localScale = Vector3.one;

        SpriteRenderer playerSr = playerObj.AddComponent<SpriteRenderer>();
        playerSr.sprite = whiteSprite;
        playerSr.color = new Color(0.20f, 0.65f, 1.0f, 1f);
        playerSr.sortingOrder = 10;

        Rigidbody2D playerRb = playerObj.AddComponent<Rigidbody2D>();
        playerRb.freezeRotation = true;
        playerRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        playerRb.gravityScale = 3.0f;

        BoxCollider2D playerCol = playerObj.AddComponent<BoxCollider2D>();
        playerCol.size = Vector2.one;

        PlayerRotatorController rotator = playerObj.AddComponent<PlayerRotatorController>();
        rotator.levelRoot = levelRootObj.transform;

        camController.targetPlayer = playerObj.transform;
        gameManager.playerStartPos = new Vector3(0f, 1.5f, 0f);

        // 6. uGUI 캔버스 및 버튼 이벤트 자동 조립
        SpeedrunUIBuilder.BuildAllUI(gameManager);

        EditorUtility.SetDirty(gameSystemRoot);
        EditorUtility.SetDirty(mainCam.gameObject);
        EditorUtility.SetDirty(levelRootObj);
        EditorUtility.SetDirty(playerObj);

        Undo.RegisterCreatedObjectUndo(gameSystemRoot, "Generate Speedrun Level");
        Undo.RegisterCreatedObjectUndo(levelRootObj, "Generate LevelRoot");
        Undo.RegisterCreatedObjectUndo(playerObj, "Generate Player");

        EditorUtility.DisplayDialog(
            "완료",
            $"90도 차원 스피드런 확장 레벨({levelDesign.segmentCount}개 세그먼트) 생성이 완료되었습니다.",
            "확인"
        );
    }

    private static void BuildProceduralLevel(Transform levelRoot, LevelDesignManager cfg, Sprite whiteSprite)
    {
        int totalSegments = Mathf.Max(5, cfg.segmentCount);
        float baseChunkLen = Mathf.Max(28f, cfg.chunkLength);
        System.Random rng = new System.Random(cfg.randomSeed);

        // 시작 위치 뒤쪽 안전 벽 생성 (낙사 방지)
        CreateGroundBlock(levelRoot, "StartBackWall", new Vector2(-6.5f, 4f), new Vector2(1f, 10f), 0f, whiteSprite);
        CreateGroundBlock(levelRoot, "StartLeadFloor", new Vector2(-3f, -0.5f), new Vector2(6f, 1f), 0f, whiteSprite);

        Vector2 cursor = Vector2.zero;
        Vector2 forward = Vector2.right;
        Vector2 up = Vector2.up;

        int consecutiveTurnChunks = 0;

        for (int i = 0; i < totalSegments; i++)
        {
            int chunkType;

            if (i == 0)
            {
                chunkType = 0;
            }
            else if (i == totalSegments - 1)
            {
                chunkType = rng.NextDouble() < 0.5 ? 0 : 3;
            }
            else if (consecutiveTurnChunks >= 2)
            {
                // 벽/절벽 청크가 최대 2번 연속된 후에는 반드시 전투/콤보 청크(A 또는 D) 강제 배치
                chunkType = rng.NextDouble() < 0.55 ? 0 : 3;
            }
            else
            {
                // 전투/콤보 청크(A, D) 58% / 수직 벽·절벽 청크(B, C) 42%
                double roll = rng.NextDouble();
                if (roll < 0.34)
                {
                    chunkType = 0; // 청크 A: 긴 직선 가속 + 순찰 (1~2마리)
                }
                else if (roll < 0.58)
                {
                    chunkType = 3; // 청크 D: 긴 직선 + 3연속 머리 밟기 체인
                }
                else if (roll < 0.79)
                {
                    chunkType = 1; // 청크 B: 수직 벽 돌파 ↑
                }
                else
                {
                    chunkType = 2; // 청크 C: 절벽 낙하 ↓
                }
            }

            if (chunkType == 1 || chunkType == 2)
            {
                consecutiveTurnChunks++;
            }
            else
            {
                consecutiveTurnChunks = 0;
            }

            float angleDeg = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;
            GameObject chunkObj = new GameObject($"Chunk_{i:D3}_Type{(char)('A' + chunkType)}");
            chunkObj.transform.SetParent(levelRoot, false);
            chunkObj.transform.localPosition = new Vector3(cursor.x, cursor.y, 0f);
            chunkObj.transform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);

            switch (chunkType)
            {
                case 0: // 청크 A: 긴 직선 가속 + 몬스터 순찰 (1~2마리)
                {
                    float straightLen = baseChunkLen * 1.25f;
                    float safeMinX = CornerSafeMargin;
                    float safeMaxX = straightLen - CornerSafeMargin;

                    CreateGroundBlock(chunkObj.transform, "Floor_A", new Vector2(straightLen * 0.5f, -0.5f), new Vector2(straightLen, 1f), 0f, whiteSprite);

                    int enemyCount = (i == 0) ? 1 : rng.Next(1, 3);
                    if (enemyCount == 1)
                    {
                        float centerX = straightLen * 0.5f;
                        float maxAllowedRange = Mathf.Max(0.5f, (safeMaxX - safeMinX) * 0.38f);
                        float patrolRange = Mathf.Min(3.8f, maxAllowedRange);
                        SpawnEnemy(chunkObj.transform, "Enemy_Patrol_1", new Vector2(centerX, 0.5f), patrolRange, whiteSprite);
                    }
                    else
                    {
                        float span = safeMaxX - safeMinX;
                        float pos1 = safeMinX + span * 0.25f;
                        float pos2 = safeMinX + span * 0.75f;
                        float maxAllowedRange = Mathf.Max(0.5f, span * 0.18f);
                        float patrolRange = Mathf.Min(2.8f, maxAllowedRange);

                        SpawnEnemy(chunkObj.transform, "Enemy_Patrol_1", new Vector2(pos1, 0.5f), patrolRange, whiteSprite);
                        SpawnEnemy(chunkObj.transform, "Enemy_Patrol_2", new Vector2(pos2, 0.5f), patrolRange, whiteSprite);
                    }

                    cursor += forward * straightLen;
                    break;
                }

                case 1: // 청크 B: 수직 벽 돌파 ↑ (모서리 전후 6유닛 이상 몬스터 미배치)
                {
                    float safeApproach = Mathf.Max(CornerSafeMargin + 4.0f, baseChunkLen * 0.55f);
                    float verticalClimb = Mathf.Max(CornerSafeMargin + 5.0f, baseChunkLen * 0.70f);

                    CreateGroundBlock(chunkObj.transform, "ApproachFloor_B", new Vector2(safeApproach * 0.5f, -0.5f), new Vector2(safeApproach + 1f, 1f), 0f, whiteSprite);
                    CreateGroundBlock(chunkObj.transform, "VerticalWall_B", new Vector2(safeApproach + 0.5f, verticalClimb * 0.5f - 0.5f), new Vector2(1f, verticalClimb + 1f), 0f, whiteSprite);
                    CreateGroundBlock(chunkObj.transform, "UpperGuide_B", new Vector2(safeApproach + 0.5f, verticalClimb + 1.5f), new Vector2(1f, 3f), 0f, whiteSprite);

                    cursor = cursor + (forward * safeApproach) + (up * verticalClimb);
                    Vector2 nextForward = up;
                    Vector2 nextUp = -forward;
                    forward = nextForward;
                    up = nextUp;
                    break;
                }

                case 2: // 청크 C: 절벽 낙하 ↓ (모서리 전후 6유닛 이상 몬스터 미배치)
                {
                    float safeApproach = Mathf.Max(CornerSafeMargin + 4.0f, baseChunkLen * 0.55f);
                    float cliffDrop = Mathf.Max(CornerSafeMargin + 5.0f, baseChunkLen * 0.70f);

                    CreateGroundBlock(chunkObj.transform, "ApproachFloor_C", new Vector2(safeApproach * 0.5f, -0.5f), new Vector2(safeApproach, 1f), 0f, whiteSprite);
                    CreateGroundBlock(chunkObj.transform, "CliffWall_C", new Vector2(safeApproach - 0.5f, -cliffDrop * 0.5f - 0.5f), new Vector2(1f, cliffDrop + 1f), 0f, whiteSprite);
                    CreateGroundBlock(chunkObj.transform, "LowerGuide_C", new Vector2(safeApproach - 0.5f, -cliffDrop - 1.5f), new Vector2(1f, 3f), 0f, whiteSprite);

                    cursor = cursor + (forward * safeApproach) - (up * cliffDrop);
                    Vector2 nextForward = -up;
                    Vector2 nextUp = forward;
                    forward = nextForward;
                    up = nextUp;
                    break;
                }

                case 3: // 청크 D: 긴 직선 + 연속 머리 밟기 체인 (모서리 6유닛 안전 여백 내 3마리 배치)
                {
                    float chainLen = baseChunkLen * 1.35f;
                    float safeMinX = CornerSafeMargin;
                    float safeMaxX = chainLen - CornerSafeMargin;

                    CreateGroundBlock(chunkObj.transform, "Floor_D", new Vector2(chainLen * 0.5f, -0.5f), new Vector2(chainLen, 1f), 0f, whiteSprite);

                    float span = safeMaxX - safeMinX;
                    float[] ratios = new float[] { 0.14f, 0.50f, 0.86f };
                    float chainPatrolRange = Mathf.Min(1.2f, span * 0.08f);

                    for (int m = 0; m < 3; m++)
                    {
                        float posX = safeMinX + span * ratios[m];
                        SpawnEnemy(chunkObj.transform, $"Enemy_Chain_{m + 1}", new Vector2(posX, 0.5f), chainPatrolRange, whiteSprite);
                    }

                    cursor += forward * chainLen;
                    break;
                }
            }
        }

        // 최종 차원 게이트 (Goal) 배치
        float finalAngleDeg = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;
        GameObject goalPad = new GameObject("GoalPlatform");
        goalPad.transform.SetParent(levelRoot, false);
        goalPad.transform.localPosition = new Vector3(cursor.x, cursor.y, 0f);
        goalPad.transform.localRotation = Quaternion.Euler(0f, 0f, finalAngleDeg);

        CreateGroundBlock(goalPad.transform, "GoalFloor", new Vector2(5f, -0.5f), new Vector2(10f, 1f), 0f, whiteSprite);
        CreateGroundBlock(goalPad.transform, "GoalEndStopper", new Vector2(9.5f, 3.5f), new Vector2(1f, 8f), 0f, whiteSprite);

        GameObject goalGate = new GameObject("DimensionGoalGate");
        goalGate.transform.SetParent(goalPad.transform, false);
        goalGate.transform.localPosition = new Vector3(6.5f, 3.0f, 0f);
        goalGate.transform.localScale = new Vector3(2.2f, 6.0f, 1f);
        goalGate.tag = "Goal";

        SpriteRenderer goalSr = goalGate.AddComponent<SpriteRenderer>();
        goalSr.sprite = whiteSprite;
        goalSr.color = new Color(0.15f, 0.95f, 0.45f, 0.88f);
        goalSr.sortingOrder = 5;

        BoxCollider2D goalCol = goalGate.AddComponent<BoxCollider2D>();
        goalCol.size = Vector2.one;
        goalCol.isTrigger = true;
    }

    private static void CreateGroundBlock(Transform parent, string name, Vector2 localPos, Vector2 size, float localAngleZ, Sprite sprite)
    {
        GameObject block = new GameObject(name);
        block.transform.SetParent(parent, false);
        block.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        block.transform.localRotation = Quaternion.Euler(0f, 0f, localAngleZ);
        block.transform.localScale = new Vector3(size.x, size.y, 1f);
        block.tag = "Ground";

        SpriteRenderer sr = block.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = new Color(0.52f, 0.56f, 0.62f, 1f);
        sr.sortingOrder = 2;

        BoxCollider2D col = block.AddComponent<BoxCollider2D>();
        col.size = Vector2.one;
    }

    private static void SpawnEnemy(Transform parent, string name, Vector2 localPos, float patrolRange, Sprite sprite)
    {
        GameObject enemy = new GameObject(name);
        enemy.transform.SetParent(parent, false);
        enemy.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        enemy.transform.localScale = new Vector3(0.95f, 0.95f, 1f);
        enemy.tag = "Enemy";

        SpriteRenderer sr = enemy.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = new Color(0.95f, 0.22f, 0.25f, 1f);
        sr.sortingOrder = 8;

        Rigidbody2D rb = enemy.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.freezeRotation = true;

        BoxCollider2D col = enemy.AddComponent<BoxCollider2D>();
        col.size = Vector2.one;

        DimensionEnemy ai = enemy.AddComponent<DimensionEnemy>();
        ai.patrolSpeed = 2.2f;
        ai.patrolRange = patrolRange;
    }

    private static Sprite GetOrCreateWhiteSquareSprite()
    {
        if (!AssetDatabase.IsValidFolder(SpriteFolder))
        {
            AssetDatabase.CreateFolder("Assets", "GeneratedSprites");
        }

        if (!File.Exists(SpriteAssetPath))
        {
            Texture2D tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[32 * 32];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }
            tex.SetPixels(pixels);
            tex.Apply();

            byte[] pngBytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            File.WriteAllBytes(SpriteAssetPath, pngBytes);
            AssetDatabase.ImportAsset(SpriteAssetPath, ImportAssetOptions.ForceUpdate);
        }

        TextureImporter importer = AssetImporter.GetAtPath(SpriteAssetPath) as TextureImporter;
        if (importer != null)
        {
            bool needsReimport = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                needsReimport = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                needsReimport = true;
            }
            if (Mathf.Abs(importer.spritePixelsPerUnit - 32f) > 0.01f)
            {
                importer.spritePixelsPerUnit = 32f;
                needsReimport = true;
            }
            if (importer.filterMode != FilterMode.Point)
            {
                importer.filterMode = FilterMode.Point;
                needsReimport = true;
            }

            if (needsReimport)
            {
                importer.SaveAndReimport();
            }
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(SpriteAssetPath);
    }

    private static void DestroyExistingByName(string objName)
    {
        GameObject existing = GameObject.Find(objName);
        while (existing != null)
        {
            Object.DestroyImmediate(existing);
            existing = GameObject.Find(objName);
        }
    }

    private static void EnsureTagExists(string tagName)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets == null || assets.Length == 0) return;

        SerializedObject tagManager = new SerializedObject(assets[0]);
        SerializedProperty tagsProp = tagManager.FindProperty("tags");
        if (tagsProp == null) return;

        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            SerializedProperty t = tagsProp.GetArrayElementAtIndex(i);
            if (t.stringValue == tagName)
            {
                return;
            }
        }

        int insertIndex = tagsProp.arraySize;
        tagsProp.InsertArrayElementAtIndex(insertIndex);
        tagsProp.GetArrayElementAtIndex(insertIndex).stringValue = tagName;
        tagManager.ApplyModifiedProperties();
    }
}
#endif
