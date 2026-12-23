using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class BiomePropGenerator : MonoBehaviour
{
    [Header("Map Area Settings (Auto-syncs with FourBiomeMapGenerator if found)")]
    public float mapWidth = 48f;
    public float mapHeight = 28f;
    public float borderPadding = 2.5f;
    public float playerSafeRadius = 3.5f;

    [Header("Prop Count Per Biome")]
    public int solidObstaclesPerBiome = 8;
    public int decorativePropsPerBiome = 10;
    public float minPropSpacing = 2.2f;

    private readonly List<Vector2> placedPositions = new List<Vector2>();

    private static Sprite squareSprite;
    private static Sprite circleSprite;
    private static Sprite triangleSprite;

    private void Awake()
    {
        if (transform.childCount == 0)
        {
            GenerateAllProps();
        }
    }

    [ContextMenu("Generate Biome Props Now")]
    public void GenerateAllProps()
    {
        ClearExistingProps();
        SyncMapDimensions();
        EnsureProceduralSprites();

        float halfW = mapWidth * 0.5f;
        float halfH = mapHeight * 0.5f;

        // 1. 좌상단: 초원 (Grassland)
        Rect grasslandRect = new Rect(-halfW + borderPadding, 0.8f, halfW - borderPadding - 0.8f, halfH - borderPadding - 0.8f);
        PopulateGrassland(grasslandRect);

        // 2. 우상단: 사막 (Desert)
        Rect desertRect = new Rect(0.8f, 0.8f, halfW - borderPadding - 0.8f, halfH - borderPadding - 0.8f);
        PopulateDesert(desertRect);

        // 3. 좌하단: 얼음 (Ice)
        Rect iceRect = new Rect(-halfW + borderPadding, -halfH + borderPadding, halfW - borderPadding - 0.8f, halfH - borderPadding - 0.8f);
        PopulateIce(iceRect);

        // 4. 우하단: 습지 (Wetland)
        Rect wetlandRect = new Rect(0.8f, -halfH + borderPadding, halfW - borderPadding - 0.8f, halfH - borderPadding - 0.8f);
        PopulateWetland(wetlandRect);
    }

    public void ClearExistingProps()
    {
        placedPositions.Clear();
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }
    }

    private void SyncMapDimensions()
    {
        FourBiomeMapGenerator mapGen = FindFirstObjectByType<FourBiomeMapGenerator>();
        if (mapGen != null)
        {
            mapWidth = mapGen.mapWidth;
            mapHeight = mapGen.mapHeight;
        }
    }

    // ---------------------------------------------------------
    // 1. 초원 (Grassland): 나무(장애물) + 풀덤불(장식)
    // ---------------------------------------------------------
    private void PopulateGrassland(Rect area)
    {
        for (int i = 0; i < solidObstaclesPerBiome; i++)
        {
            if (!TryGetValidPosition(area, out Vector2 pos)) continue;

            float scale = Random.Range(1.1f, 1.6f);
            GameObject tree = CreatePropRoot("Grass_Tree", pos, Vector2.one * scale);

            // 나무 수관 (진한 초록 원형)
            AddVisualLayer(tree.transform, "Canopy", circleSprite, new Color(0.11f, 0.45f, 0.18f, 1f), Vector2.zero, Vector2.one, 4);
            // 나무 하이라이트 (밝은 초록 원형)
            AddVisualLayer(tree.transform, "CanopyTop", circleSprite, new Color(0.18f, 0.58f, 0.24f, 1f), new Vector2(-0.1f, 0.1f), Vector2.one * 0.65f, 5);

            CircleCollider2D col = tree.AddComponent<CircleCollider2D>();
            col.radius = 0.42f;
            col.isTrigger = false;
        }

        for (int i = 0; i < decorativePropsPerBiome; i++)
        {
            if (!TryGetValidPosition(area, out Vector2 pos)) continue;

            float scale = Random.Range(0.5f, 0.85f);
            GameObject bush = CreatePropRoot("Grass_Tuft", pos, Vector2.one * scale);
            AddVisualLayer(bush.transform, "LeafA", triangleSprite, new Color(0.24f, 0.52f, 0.22f, 0.85f), new Vector2(-0.15f, 0f), new Vector2(0.5f, 0.7f), -4);
            AddVisualLayer(bush.transform, "LeafB", triangleSprite, new Color(0.30f, 0.60f, 0.26f, 0.85f), new Vector2(0.15f, 0f), new Vector2(0.5f, 0.85f), -4);
        }
    }

    // ---------------------------------------------------------
    // 2. 사막 (Desert): 선인장 & 사막 바위(장애물) + 모래 언덕(장식)
    // ---------------------------------------------------------
    private void PopulateDesert(Rect area)
    {
        for (int i = 0; i < solidObstaclesPerBiome; i++)
        {
            if (!TryGetValidPosition(area, out Vector2 pos)) continue;

            if (i % 2 == 0)
            {
                // 선인장
                float scale = Random.Range(0.95f, 1.35f);
                GameObject cactus = CreatePropRoot("Desert_Cactus", pos, Vector2.one * scale);
                Color cactusColor = new Color(0.18f, 0.52f, 0.24f, 1f);

                AddVisualLayer(cactus.transform, "Stem", squareSprite, cactusColor, Vector2.zero, new Vector2(0.36f, 1.15f), 4);
                AddVisualLayer(cactus.transform, "ArmLeft", squareSprite, cactusColor, new Vector2(-0.28f, 0.12f), new Vector2(0.28f, 0.24f), 4);
                AddVisualLayer(cactus.transform, "ArmRight", squareSprite, cactusColor, new Vector2(0.28f, -0.05f), new Vector2(0.28f, 0.24f), 4);

                BoxCollider2D col = cactus.AddComponent<BoxCollider2D>();
                col.size = new Vector2(0.55f, 1.1f);
                col.isTrigger = false;
            }
            else
            {
                // 사막 바위
                float scale = Random.Range(1.0f, 1.5f);
                GameObject rock = CreatePropRoot("Desert_Rock", pos, Vector2.one * scale);
                AddVisualLayer(rock.transform, "RockBase", circleSprite, new Color(0.56f, 0.43f, 0.28f, 1f), Vector2.zero, new Vector2(1.1f, 0.85f), 3);
                AddVisualLayer(rock.transform, "RockTop", triangleSprite, new Color(0.66f, 0.52f, 0.35f, 1f), new Vector2(0f, 0.1f), new Vector2(0.8f, 0.65f), 4);

                CircleCollider2D col = rock.AddComponent<CircleCollider2D>();
                col.radius = 0.44f;
                col.isTrigger = false;
            }
        }

        for (int i = 0; i < decorativePropsPerBiome; i++)
        {
            if (!TryGetValidPosition(area, out Vector2 pos)) continue;

            float scale = Random.Range(0.8f, 1.4f);
            GameObject dune = CreatePropRoot("Desert_SandDune", pos, Vector2.one * scale);
            AddVisualLayer(dune.transform, "Dune", circleSprite, new Color(0.86f, 0.74f, 0.48f, 0.75f), Vector2.zero, new Vector2(1.4f, 0.55f), -5);
        }
    }

    // ---------------------------------------------------------
    // 3. 얼음 (Ice): 빙하 수정 기둥(장애물) + 눈더미(장식)
    // ---------------------------------------------------------
    private void PopulateIce(Rect area)
    {
        for (int i = 0; i < solidObstaclesPerBiome; i++)
        {
            if (!TryGetValidPosition(area, out Vector2 pos)) continue;

            float scale = Random.Range(1.0f, 1.55f);
            GameObject crystal = CreatePropRoot("Ice_Pillar", pos, Vector2.one * scale);

            AddVisualLayer(crystal.transform, "CrystalMain", triangleSprite, new Color(0.45f, 0.82f, 0.98f, 0.95f), Vector2.zero, new Vector2(0.85f, 1.25f), 4);
            AddVisualLayer(crystal.transform, "CrystalShard", triangleSprite, new Color(0.85f, 0.96f, 1.0f, 0.95f), new Vector2(0.22f, -0.1f), new Vector2(0.55f, 0.85f), 5);

            CircleCollider2D col = crystal.AddComponent<CircleCollider2D>();
            col.radius = 0.4f;
            col.isTrigger = false;
        }

        for (int i = 0; i < decorativePropsPerBiome; i++)
        {
            if (!TryGetValidPosition(area, out Vector2 pos)) continue;

            float scale = Random.Range(0.7f, 1.3f);
            GameObject snow = CreatePropRoot("Ice_SnowDrift", pos, Vector2.one * scale);
            AddVisualLayer(snow.transform, "SnowPatch", circleSprite, new Color(0.92f, 0.98f, 1.0f, 0.8f), Vector2.zero, new Vector2(1.2f, 0.7f), -5);
        }
    }

    // ---------------------------------------------------------
    // 4. 습지 (Wetland): 진흙 둔덕/갈대(장애물) + 연못 웅덩이(장식)
    // ---------------------------------------------------------
    private void PopulateWetland(Rect area)
    {
        for (int i = 0; i < solidObstaclesPerBiome; i++)
        {
            if (!TryGetValidPosition(area, out Vector2 pos)) continue;

            float scale = Random.Range(1.0f, 1.45f);
            GameObject mound = CreatePropRoot("Wetland_MudMound", pos, Vector2.one * scale);

            AddVisualLayer(mound.transform, "MudBase", circleSprite, new Color(0.28f, 0.24f, 0.18f, 1f), Vector2.zero, new Vector2(1.05f, 0.85f), 3);
            AddVisualLayer(mound.transform, "ReedLeft", triangleSprite, new Color(0.32f, 0.48f, 0.22f, 1f), new Vector2(-0.18f, 0.2f), new Vector2(0.25f, 0.85f), 4);
            AddVisualLayer(mound.transform, "ReedRight", triangleSprite, new Color(0.38f, 0.54f, 0.25f, 1f), new Vector2(0.16f, 0.25f), new Vector2(0.25f, 0.95f), 4);

            CircleCollider2D col = mound.AddComponent<CircleCollider2D>();
            col.radius = 0.42f;
            col.isTrigger = false;
        }

        for (int i = 0; i < decorativePropsPerBiome; i++)
        {
            if (!TryGetValidPosition(area, out Vector2 pos)) continue;

            float scale = Random.Range(0.9f, 1.5f);
            GameObject puddle = CreatePropRoot("Wetland_WaterPond", pos, Vector2.one * scale);

            // 물웅덩이 & 연잎 (통과 가능한 바닥 장식)
            AddVisualLayer(puddle.transform, "Water", circleSprite, new Color(0.10f, 0.25f, 0.36f, 0.85f), Vector2.zero, new Vector2(1.35f, 0.95f), -6);
            AddVisualLayer(puddle.transform, "LilyPad", circleSprite, new Color(0.22f, 0.52f, 0.28f, 0.95f), new Vector2(0.2f, 0.1f), new Vector2(0.35f, 0.35f), -5);
        }
    }

    // ---------------------------------------------------------
    // 유틸리티 및 프로시저럴 2D 스프라이트 생성
    // ---------------------------------------------------------
    private bool TryGetValidPosition(Rect area, out Vector2 result)
    {
        for (int attempt = 0; attempt < 25; attempt++)
        {
            float x = Random.Range(area.xMin, area.xMax);
            float y = Random.Range(area.yMin, area.yMax);
            Vector2 candidate = new Vector2(x, y);

            // 플레이어 초기 스폰 구역(0,0) 보호
            if (candidate.magnitude < playerSafeRadius) continue;

            bool tooClose = false;
            for (int i = 0; i < placedPositions.Count; i++)
            {
                if (Vector2.Distance(candidate, placedPositions[i]) < minPropSpacing)
                {
                    tooClose = true;
                    break;
                }
            }

            if (!tooClose)
            {
                placedPositions.Add(candidate);
                result = candidate;
                return true;
            }
        }

        result = Vector2.zero;
        return false;
    }

    private GameObject CreatePropRoot(string propName, Vector2 pos, Vector2 scale)
    {
        GameObject obj = new GameObject(propName);
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        obj.transform.localScale = new Vector3(scale.x, scale.y, 1f);
        return obj;
    }

    private void AddVisualLayer(Transform parent, string partName, Sprite sprite, Color color, Vector2 localOffset, Vector2 localScale, int sortingOrder)
    {
        GameObject part = new GameObject(partName);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = new Vector3(localOffset.x, localOffset.y, 0f);
        part.transform.localScale = new Vector3(localScale.x, localScale.y, 1f);

        SpriteRenderer sr = part.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
    }

    private static void EnsureProceduralSprites()
    {
        if (squareSprite == null)
        {
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.Apply();
            squareSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        }

        if (circleSprite == null)
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = (size - 1) * 0.5f;
            float radius = size * 0.48f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    tex.SetPixel(x, y, dist <= radius ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        if (triangleSprite == null)
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                float normalizedY = (float)y / (size - 1);
                float halfWidthAtY = (1f - normalizedY) * (size * 0.48f);
                float centerX = (size - 1) * 0.5f;

                for (int x = 0; x < size; x++)
                {
                    bool inside = Mathf.Abs(x - centerX) <= halfWidthAtY;
                    tex.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            triangleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }

#if UNITY_EDITOR
    [MenuItem("Hunting/Generate Biome Props")]
    public static void GeneratePropsFromMenu()
    {
        BiomePropGenerator existing = FindFirstObjectByType<BiomePropGenerator>();
        if (existing == null)
        {
            GameObject root = new GameObject("BiomeProps");
            root.transform.position = Vector3.zero;
            existing = root.AddComponent<BiomePropGenerator>();
        }

        existing.GenerateAllProps();
        Selection.activeGameObject = existing.gameObject;
        Undo.RegisterCreatedObjectUndo(existing.gameObject, "Generate Biome Props");
        Debug.Log("[BiomePropGenerator] 4개 바이옴 구역별 조형물(장애물 및 바닥 장식)이 생성되었습니다.");
    }
#endif
}
