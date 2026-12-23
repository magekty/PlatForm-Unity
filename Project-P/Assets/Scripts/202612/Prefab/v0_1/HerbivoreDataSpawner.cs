using System.Collections.Generic;
using UnityEngine;

public class HerbivoreDataSpawner : MonoBehaviour
{
    [Header("Base Original Prefab (HerbivoreExpanded 부착 필수)")]
    public GameObject herbivoreBasePrefab;

    [Header("ScriptableObject Data Assets")]
    public List<HerbivoreData> herbivoreDataList = new List<HerbivoreData>();

    [Header("Spawn Settings")]
    public int totalSpawnCount = 16;
    public Vector2 spawnAreaSize = new Vector2(44f, 24f);
    public float safeDistanceFromPlayer = 4.5f;
    public float quadrantPadding = 2.0f;

    private BiomeZone[] cachedBiomeZones;

    private void Start()
    {
        if (herbivoreBasePrefab == null || herbivoreDataList == null || herbivoreDataList.Count == 0)
        {
            Debug.LogWarning("[HerbivoreDataSpawner] Base Prefab 또는 HerbivoreData 리스트가 비어 있습니다.");
            return;
        }

        cachedBiomeZones = FindObjectsByType<BiomeZone>(FindObjectsSortMode.None);
        SyncWithMapGenerator();
        SpawnAllHerbivores();
    }

    private void SyncWithMapGenerator()
    {
        FourBiomeMapGenerator mapGen = FindFirstObjectByType<FourBiomeMapGenerator>();
        if (mapGen != null)
        {
            spawnAreaSize = new Vector2(mapGen.mapWidth - 3f, mapGen.mapHeight - 3f);
        }
    }

    public void SpawnAllHerbivores()
    {
        Vector2 playerPos = Vector2.zero;
        PlayerHuntingController player = FindFirstObjectByType<PlayerHuntingController>();
        if (player != null)
        {
            playerPos = player.transform.position;
        }

        for (int i = 0; i < totalSpawnCount; i++)
        {
            HerbivoreData selectedData = herbivoreDataList[i % herbivoreDataList.Count];
            if (selectedData == null) continue;

            Vector2 spawnPos = GetHabitatSpawnPosition(selectedData, playerPos);
            GameObject instance = Instantiate(herbivoreBasePrefab, spawnPos, Quaternion.identity, transform);

            HerbivoreExpanded expanded = instance.GetComponent<HerbivoreExpanded>();
            if (expanded == null)
            {
                expanded = instance.AddComponent<HerbivoreExpanded>();
            }

            expanded.Initialize(selectedData, spawnPos);
        }
    }

    private Vector2 GetHabitatSpawnPosition(HerbivoreData data, Vector2 playerPos)
    {
        Rect targetRect = GetBiomeRect(data);

        for (int attempt = 0; attempt < 30; attempt++)
        {
            float rx = Random.Range(targetRect.xMin, targetRect.xMax);
            float ry = Random.Range(targetRect.yMin, targetRect.yMax);
            Vector2 candidate = new Vector2(rx, ry);

            if (Vector2.Distance(candidate, playerPos) >= safeDistanceFromPlayer)
            {
                return candidate;
            }
        }

        return new Vector2(targetRect.center.x, targetRect.center.y);
    }

    private Rect GetBiomeRect(HerbivoreData data)
    {
        float halfW = spawnAreaSize.x * 0.5f;
        float halfH = spawnAreaSize.y * 0.5f;

        if (!data.hasPreferredBiome)
        {
            return new Rect(-halfW, -halfH, spawnAreaSize.x, spawnAreaSize.y);
        }

        // 씬에 배치된 BiomeZone이 있으면 실제 구역 경계를 우선 사용
        if (cachedBiomeZones != null)
        {
            foreach (BiomeZone zone in cachedBiomeZones)
            {
                if (zone != null && zone.zoneBiome == data.preferredBiome)
                {
                    BoxCollider2D box = zone.GetComponent<BoxCollider2D>();
                    if (box != null)
                    {
                        Bounds b = box.bounds;
                        return new Rect(
                            b.min.x + quadrantPadding,
                            b.min.y + quadrantPadding,
                            Mathf.Max(2f, b.size.x - quadrantPadding * 2f),
                            Mathf.Max(2f, b.size.y - quadrantPadding * 2f)
                        );
                    }
                }
            }
        }

        // 기본 4분면 매핑 (좌상: 초원, 우상: 사막, 좌하: 얼음, 우하: 습지)
        switch (data.preferredBiome)
        {
            case BiomeManager.BiomeType.Grassland:
                return new Rect(-halfW, quadrantPadding * 0.5f, halfW - quadrantPadding, halfH - quadrantPadding);
            case BiomeManager.BiomeType.Desert:
                return new Rect(quadrantPadding * 0.5f, quadrantPadding * 0.5f, halfW - quadrantPadding, halfH - quadrantPadding);
            case BiomeManager.BiomeType.Ice:
                return new Rect(-halfW, -halfH, halfW - quadrantPadding, halfH - quadrantPadding);
            case BiomeManager.BiomeType.Wetland:
                return new Rect(quadrantPadding * 0.5f, -halfH, halfW - quadrantPadding, halfH - quadrantPadding);
            default:
                return new Rect(-halfW, -halfH, spawnAreaSize.x, spawnAreaSize.y);
        }
    }
}
