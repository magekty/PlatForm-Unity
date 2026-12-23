using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class FourBiomeMapGenerator : MonoBehaviour
{
    [Header("Expanded Map Dimensions")]
    public float mapWidth = 48f;
    public float mapHeight = 28f;
    public float wallThickness = 1.5f;

    [Header("Biome Floor Colors")]
    public Color grasslandColor = new Color(0.18f, 0.36f, 0.22f, 1f);
    public Color desertColor = new Color(0.78f, 0.65f, 0.42f, 1f);
    public Color iceColor = new Color(0.68f, 0.87f, 0.96f, 1f);
    public Color wetlandColor = new Color(0.18f, 0.36f, 0.44f, 1f);
    public Color wallColor = new Color(0.12f, 0.12f, 0.15f, 1f);

    [Header("Auto Sync Spawner Area")]
    public bool updateSpawnerAreaAutomatically = true;

    private static Sprite cachedUnitSprite;

    private void Awake()
    {
        if (transform.childCount == 0)
        {
            BuildMap();
        }
    }

    [ContextMenu("Build 4-Biome Map Now")]
    public void BuildMap()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }

        Sprite unitSprite = GetUnitSquareSprite();
        float halfW = mapWidth * 0.5f;
        float halfH = mapHeight * 0.5f;
        float quadW = halfW;
        float quadH = halfH;

        // 4분면 바이옴 구역 생성 (한 화면 동시 배치)
        CreateBiomeQuadrant("Zone_Grassland_TopLeft", BiomeManager.BiomeType.Grassland, grasslandColor,
            new Vector2(-quadW * 0.5f, quadH * 0.5f), new Vector2(quadW, quadH), unitSprite);

        CreateBiomeQuadrant("Zone_Desert_TopRight", BiomeManager.BiomeType.Desert, desertColor,
            new Vector2(quadW * 0.5f, quadH * 0.5f), new Vector2(quadW, quadH), unitSprite);

        CreateBiomeQuadrant("Zone_Ice_BottomLeft", BiomeManager.BiomeType.Ice, iceColor,
            new Vector2(-quadW * 0.5f, -quadH * 0.5f), new Vector2(quadW, quadH), unitSprite);

        CreateBiomeQuadrant("Zone_Wetland_BottomRight", BiomeManager.BiomeType.Wetland, wetlandColor,
            new Vector2(quadW * 0.5f, -quadH * 0.5f), new Vector2(quadW, quadH), unitSprite);

        // 외곽 벽 4면 생성 (플레이어 및 동물 이탈 방지)
        float outerW = mapWidth + wallThickness * 2f;
        float outerH = mapHeight + wallThickness * 2f;

        CreateWall("Wall_Top", new Vector2(0f, halfH + wallThickness * 0.5f), new Vector2(outerW, wallThickness), unitSprite);
        CreateWall("Wall_Bottom", new Vector2(0f, -halfH - wallThickness * 0.5f), new Vector2(outerW, wallThickness), unitSprite);
        CreateWall("Wall_Left", new Vector2(-halfW - wallThickness * 0.5f, 0f), new Vector2(wallThickness, outerH), unitSprite);
        CreateWall("Wall_Right", new Vector2(halfW + wallThickness * 0.5f, 0f), new Vector2(wallThickness, outerH), unitSprite);

        if (updateSpawnerAreaAutomatically)
        {
            HerbivoreDataSpawner spawner = FindFirstObjectByType<HerbivoreDataSpawner>();
            if (spawner != null)
            {
                spawner.spawnAreaSize = new Vector2(mapWidth - 3f, mapHeight - 3f);
#if UNITY_EDITOR
                EditorUtility.SetDirty(spawner);
#endif
            }
        }
    }

    private void CreateBiomeQuadrant(string objName, BiomeManager.BiomeType biome, Color color, Vector2 pos, Vector2 size, Sprite sprite)
    {
        GameObject zoneObj = new GameObject(objName);
        zoneObj.transform.SetParent(transform, false);
        zoneObj.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        zoneObj.transform.localScale = new Vector3(size.x, size.y, 1f);

        SpriteRenderer sr = zoneObj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = -10;

        BoxCollider2D box = zoneObj.AddComponent<BoxCollider2D>();
        box.size = Vector2.one;
        box.isTrigger = true;

        BiomeZone zone = zoneObj.AddComponent<BiomeZone>();
        zone.zoneBiome = biome;
    }

    private void CreateWall(string objName, Vector2 pos, Vector2 size, Sprite sprite)
    {
        GameObject wallObj = new GameObject(objName);
        wallObj.transform.SetParent(transform, false);
        wallObj.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        wallObj.transform.localScale = new Vector3(size.x, size.y, 1f);

        SpriteRenderer sr = wallObj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = wallColor;
        sr.sortingOrder = 0;

        BoxCollider2D box = wallObj.AddComponent<BoxCollider2D>();
        box.size = Vector2.one;
        box.isTrigger = false;
    }

    private static Sprite GetUnitSquareSprite()
    {
        if (cachedUnitSprite != null) return cachedUnitSprite;

        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.Apply();

        cachedUnitSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        cachedUnitSprite.name = "ProceduralUnitSquare";
        return cachedUnitSprite;
    }

#if UNITY_EDITOR
    [MenuItem("Hunting/Generate 4-Biome Map")]
    public static void GenerateMapFromMenu()
    {
        FourBiomeMapGenerator existing = FindFirstObjectByType<FourBiomeMapGenerator>();
        if (existing == null)
        {
            GameObject root = new GameObject("FourBiomeMap");
            root.transform.position = Vector3.zero;
            existing = root.AddComponent<FourBiomeMapGenerator>();
        }

        existing.BuildMap();
        Selection.activeGameObject = existing.gameObject;
        Undo.RegisterCreatedObjectUndo(existing.gameObject, "Generate 4-Biome Map");
        Debug.Log("[FourBiomeMapGenerator] 48x28 크기의 4분면 바이옴 맵과 외곽 벽이 생성되었습니다. Main Camera의 Size를 조절해 확인하세요.");
    }
#endif
}
