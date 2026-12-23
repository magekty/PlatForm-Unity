#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public static class SpeedrunLevelEditor
{
    private const string SpriteFolder = "Assets/GeneratedSprites";
    private const string SpriteAssetPath = "Assets/GeneratedSprites/WhiteSquare.png";
    private const float CornerSafeMargin = 7.0f;

    private enum EnemyVariant
    {
        StandardGround,
        WideGround,
        AerialJumpPeak
    }

    [MenuItem("Tools/Generate 90-Degree Speedrun Level")]
    public static void GenerateSpeedrunLevel()
    {
        EnsureTagExists("Ground");
        EnsureTagExists("Enemy");
        EnsureTagExists("Goal");

        DestroyExistingByName("GameSystemRoot");
        DestroyExistingByName("LevelRoot");
        DestroyExistingByName("Player");
        DestroyExistingByName("BackgroundRoot");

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
            new Color(0.07f, 0.10f, 0.19f, 1f),
            new Color(0.16f, 0.08f, 0.24f, 1f),
            new Color(0.06f, 0.18f, 0.21f, 1f),
            new Color(0.22f, 0.09f, 0.11f, 1f)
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

        GameObject levelRootObj = new GameObject("LevelRoot");
        levelRootObj.transform.position = Vector3.zero;
        levelRootObj.transform.rotation = Quaternion.identity;

        BuildProceduralLevel(levelRootObj.transform, levelDesign, whiteSprite);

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
        float baseChunkLen = Mathf.Max(30f, cfg.chunkLength);
        System.Random rng = new System.Random(cfg.randomSeed);

        // 시작 위치 뒤쪽 안전 벽 생성
        CreateGroundBlock(levelRoot, "StartBackWall", new Vector2(-6.5f, 4f), new Vector2(1f, 10f), 0f, whiteSprite);
        CreateGroundBlock(levelRoot, "StartLeadFloor", new Vector2(-3f, -0.5f), new Vector2(6f, 1f), 0f, whiteSprite);

        Vector2 cursor = Vector2.zero;
        Vector2 forward = Vector2.right;
        Vector2 up = Vector2.up;

        // 진행 방향 단계 추적: 0 = 우측(수평), +1 = 상단(수직 상승), -1 = 하단(수직 하강)
        // 180도 역주행(-2 또는 +2)을 원천 차단하여 벽 겹침 및 반대 벽 몬스터 생성 버그 방지
        int netTurnStep = 0;
        int straightRunAfterTurn = 2;

        for (int i = 0; i < totalSegments; i++)
        {
            int chunkType;

            if (i == 0)
            {
                chunkType = 0;
            }
            else if (i >= totalSegments - 2)
            {
                // 결승선 직전 2구간은 긴 직선 전투/콤보 청크로 속도감 있게 마무리
                chunkType = (i == totalSegments - 1) ? 3 : 0;
            }
            else if (straightRunAfterTurn < 2)
            {
                // 회전 직후에는 반드시 최소 2개의 긴 직진/전투 청크를 배치해 충분히 멀리 질주할 수 있게 구성
                chunkType = rng.NextDouble() < 0.55 ? 0 : 3;
            }
            else
            {
                double roll = rng.NextDouble();
                if (roll < 0.34)
                {
                    chunkType = 0; // 청크 A: 긴 직선 가속 + 다양한 크기의 몬스터 순찰
                }
                else if (roll < 0.60)
                {
                    chunkType = 3; // 청크 D: 긴 직선 + 점프 높이 연계 연속 밟기 체인
                }
                else if (roll < 0.80)
                {
                    // 현재 상단(+1) 방향으로 올라가는 중이면 다시 위로 꺾지 않고 하단(-1, 즉 수평 복귀)으로 전환
                    chunkType = (netTurnStep >= 1) ? 2 : 1;
                }
                else
                {
                    // 현재 하단(-1) 방향으로 내려가는 중이면 다시 아래로 꺾지 않고 상단(+1, 즉 수평 복귀)으로 전환
                    chunkType = (netTurnStep <= -1) ? 1 : 2;
                }
            }

            if (chunkType == 1 || chunkType == 2)
            {
                straightRunAfterTurn = 0;
            }
            else
            {
                straightRunAfterTurn++;
            }

            float angleDeg = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;
            GameObject chunkObj = new GameObject($"Chunk_{i:D3}_Type{(char)('A' + chunkType)}");
            chunkObj.transform.SetParent(levelRoot, false);
            chunkObj.transform.localPosition = new Vector3(cursor.x, cursor.y, 0f);
            chunkObj.transform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);

            switch (chunkType)
            {
                case 0: // 청크 A: 긴 직선 가속 + 다양한 크기·높이의 몬스터 순찰 (1~2마리)
                {
                    float straightLen = baseChunkLen * 1.35f;
                    float safeMinX = CornerSafeMargin;
                    float safeMaxX = straightLen - CornerSafeMargin;

                    CreateGroundBlock(chunkObj.transform, "Floor_A", new Vector2(straightLen * 0.5f, -0.5f), new Vector2(straightLen, 1f), 0f, whiteSprite);

                    int enemyCount = (i == 0) ? 1 : rng.Next(1, 3);
                    if (enemyCount == 1)
                    {
                        float centerX = straightLen * 0.5f;
                        EnemyVariant variant = (i == 0) ? EnemyVariant.WideGround : PickRandomVariant(rng);
                        float maxAllowedRange = Mathf.Max(0.8f, (safeMaxX - safeMinX) * 0.35f);
                        SpawnEnemyVariant(chunkObj.transform, "Enemy_Patrol_1", centerX, maxAllowedRange, variant, whiteSprite);
                    }
                    else
                    {
                        float span = safeMaxX - safeMinX;
                        float pos1 = safeMinX + span * 0.25f;
                        float pos2 = safeMinX + span * 0.75f;
                        float maxAllowedRange = Mathf.Max(0.6f, span * 0.16f);

                        EnemyVariant v1 = PickRandomVariant(rng);
                        EnemyVariant v2 = PickRandomVariant(rng);
                        SpawnEnemyVariant(chunkObj.transform, "Enemy_Patrol_1", pos1, maxAllowedRange, v1, whiteSprite);
                        SpawnEnemyVariant(chunkObj.transform, "Enemy_Patrol_2", pos2, maxAllowedRange, v2, whiteSprite);
                    }

                    cursor += forward * straightLen;
                    break;
                }

                case 1: // 청크 B: 수직 벽 돌파 ↑ (반시계 회전 유도 -> netTurnStep +1)
                {
                    float safeApproach = Mathf.Max(CornerSafeMargin + 5.0f, baseChunkLen * 0.60f);
                    float verticalClimb = Mathf.Max(CornerSafeMargin + 6.0f, baseChunkLen * 0.75f);

                    CreateGroundBlock(chunkObj.transform, "ApproachFloor_B", new Vector2(safeApproach * 0.5f, -0.5f), new Vector2(safeApproach + 1f, 1f), 0f, whiteSprite);
                    CreateGroundBlock(chunkObj.transform, "VerticalWall_B", new Vector2(safeApproach + 0.5f, verticalClimb * 0.5f - 0.5f), new Vector2(1f, verticalClimb + 1f), 0f, whiteSprite);
                    CreateGroundBlock(chunkObj.transform, "UpperGuide_B", new Vector2(safeApproach + 0.5f, verticalClimb + 1.5f), new Vector2(1f, 3f), 0f, whiteSprite);

                    cursor = cursor + (forward * safeApproach) + (up * verticalClimb);
                    Vector2 nextForward = up;
                    Vector2 nextUp = -forward;
                    forward = nextForward;
                    up = nextUp;
                    netTurnStep++;
                    break;
                }

                case 2: // 청크 C: 절벽 낙하 ↓ (시계 회전 유도 -> netTurnStep -1)
                {
                    float safeApproach = Mathf.Max(CornerSafeMargin + 5.0f, baseChunkLen * 0.60f);
                    float cliffDrop = Mathf.Max(CornerSafeMargin + 6.0f, baseChunkLen * 0.75f);

                    CreateGroundBlock(chunkObj.transform, "ApproachFloor_C", new Vector2(safeApproach * 0.5f, -0.5f), new Vector2(safeApproach, 1f), 0f, whiteSprite);
                    CreateGroundBlock(chunkObj.transform, "CliffWall_C", new Vector2(safeApproach - 0.5f, -cliffDrop * 0.5f - 0.5f), new Vector2(1f, cliffDrop + 1f), 0f, whiteSprite);
                    CreateGroundBlock(chunkObj.transform, "LowerGuide_C", new Vector2(safeApproach - 0.5f, -cliffDrop - 1.5f), new Vector2(1f, 3f), 0f, whiteSprite);

                    cursor = cursor + (forward * safeApproach) - (up * cliffDrop);
                    Vector2 nextForward = -up;
                    Vector2 nextUp = forward;
                    forward = nextForward;
                    up = nextUp;
                    netTurnStep--;
                    break;
                }

                case 3: // 청크 D: 긴 직선 + 점프 높이에 맞춘 지면/공중 연계 연속 밟기 체인 (3마리)
                {
                    float chainLen = baseChunkLen * 1.45f;
                    float safeMinX = CornerSafeMargin;
                    float safeMaxX = chainLen - CornerSafeMargin;

                    CreateGroundBlock(chunkObj.transform, "Floor_D", new Vector2(chainLen * 0.5f, -0.5f), new Vector2(chainLen, 1f), 0f, whiteSprite);

                    float span = safeMaxX - safeMinX;
                    float[] ratios = new float[] { 0.14f, 0.50f, 0.86f };
                    float chainPatrolRange = Mathf.Min(1.2f, span * 0.07f);

                    // 1번(광폭 지면형) -> 2번(점프 고점 부유형) -> 3번(광폭 지면형) 리듬 배치로 고속 콤보 유도
                    EnemyVariant[] pattern = new EnemyVariant[]
                    {
                        EnemyVariant.WideGround,
                        EnemyVariant.AerialJumpPeak,
                        EnemyVariant.WideGround
                    };

                    for (int m = 0; m < 3; m++)
                    {
                        float posX = safeMinX + span * ratios[m];
                        SpawnEnemyVariant(chunkObj.transform, $"Enemy_Chain_{m + 1}", posX, chainPatrolRange, pattern[m], whiteSprite);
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

        CreateGroundBlock(goalPad.transform, "GoalFloor", new Vector2(6f, -0.5f), new Vector2(12f, 1f), 0f, whiteSprite);
        CreateGroundBlock(goalPad.transform, "GoalEndStopper", new Vector2(11.5f, 3.5f), new Vector2(1f, 8f), 0f, whiteSprite);

        GameObject goalGate = new GameObject("DimensionGoalGate");
        goalGate.transform.SetParent(goalPad.transform, false);
        goalGate.transform.localPosition = new Vector3(8.0f, 3.0f, 0f);
        goalGate.transform.localScale = new Vector3(2.4f, 6.0f, 1f);
        goalGate.tag = "Goal";

        SpriteRenderer goalSr = goalGate.AddComponent<SpriteRenderer>();
        goalSr.sprite = whiteSprite;
        goalSr.color = new Color(0.15f, 0.95f, 0.45f, 0.88f);
        goalSr.sortingOrder = 5;

        BoxCollider2D goalCol = goalGate.AddComponent<BoxCollider2D>();
        goalCol.size = Vector2.one;
        goalCol.isTrigger = true;
    }

    private static EnemyVariant PickRandomVariant(System.Random rng)
    {
        double v = rng.NextDouble();
        if (v < 0.42) return EnemyVariant.WideGround;
        if (v < 0.74) return EnemyVariant.AerialJumpPeak;
        return EnemyVariant.StandardGround;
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

    private static void SpawnEnemyVariant(Transform parent, string name, float posX, float maxPatrolRange, EnemyVariant variant, Sprite sprite)
    {
        Vector3 scale;
        float posY;
        Color color;
        float speed;
        float range;
        bool isAerial = false;

        switch (variant)
        {
            case EnemyVariant.WideGround:
                // 고속 주행(18~24) 중에도 밟기 편하도록 가로 폭을 1.85배로 넓힌 지면형 몬스터
                scale = new Vector3(1.85f, 0.95f, 1f);
                posY = 0.48f;
                color = new Color(0.96f, 0.36f, 0.18f, 1f);
                speed = 1.8f;
                range = Mathf.Min(3.4f, maxPatrolRange);
                break;

            case EnemyVariant.AerialJumpPeak:
                // 점프 최고 높이(약 2.6유닛)에 맞춰 공중에 부유하며 넓은 밟기 판정을 제공하는 공중형 몬스터
                scale = new Vector3(1.55f, 0.85f, 1f);
                posY = 2.60f;
                color = new Color(0.95f, 0.22f, 0.68f, 1f);
                speed = 2.1f;
                range = Mathf.Min(2.8f, maxPatrolRange);
                isAerial = true;
                break;

            default:
                // 표준 순찰형 몬스터 (기존 대비 가로 판정 여유 확대)
                scale = new Vector3(1.25f, 1.05f, 1f);
                posY = 0.53f;
                color = new Color(0.95f, 0.22f, 0.25f, 1f);
                speed = 2.3f;
                range = Mathf.Min(3.2f, maxPatrolRange);
                break;
        }

        GameObject enemy = new GameObject(name);
        enemy.transform.SetParent(parent, false);
        enemy.transform.localPosition = new Vector3(posX, posY, 0f);
        enemy.transform.localScale = scale;
        enemy.tag = "Enemy";

        SpriteRenderer sr = enemy.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = 8;

        Rigidbody2D rb = enemy.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.freezeRotation = true;

        BoxCollider2D col = enemy.AddComponent<BoxCollider2D>();
        col.size = Vector2.one;

        DimensionEnemy ai = enemy.AddComponent<DimensionEnemy>();
        ai.patrolSpeed = speed;
        ai.patrolRange = range;
        ai.isAerialHover = isAerial;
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
