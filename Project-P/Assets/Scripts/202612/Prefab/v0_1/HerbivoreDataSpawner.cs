using UnityEngine;

public class HerbivoreDataSpawner : MonoBehaviour
{
    [Header("Original Prefab (Herbivore_Base)")]
    public HerbivoreExpanded herbivoreBasePrefab;

    [Header("ScriptableObject Data Assets")]
    public HerbivoreData[] herbivoreDataList;

    [Header("Spawn Settings")]
    public int totalSpawnCount = 18;
    public Vector2 spawnAreaSize = new Vector2(24f, 14f);
    public float minSafeDistanceFromPlayer = 4f;

    private void Start()
    {
        SpawnAllFromData();
    }

    public void SpawnAllFromData()
    {
        if (herbivoreBasePrefab == null)
        {
            Debug.LogWarning("[HerbivoreDataSpawner] Herbivore_Base 프리팹이 연결되지 않았습니다.");
            return;
        }

        if (herbivoreDataList == null || herbivoreDataList.Length == 0)
        {
            Debug.LogWarning("[HerbivoreDataSpawner] 등록된 HerbivoreData 에셋이 없습니다.");
            return;
        }

        PlayerHuntingController player = FindFirstObjectByType<PlayerHuntingController>();
        Vector2 playerPos = player != null ? (Vector2)player.transform.position : Vector2.zero;

        for (int i = 0; i < totalSpawnCount; i++)
        {
            HerbivoreData chosenData = herbivoreDataList[Random.Range(0, herbivoreDataList.Length)];
            if (chosenData == null) continue;

            Vector2 spawnPos = GetValidRandomPosition(playerPos);
            HerbivoreExpanded instance = Instantiate(herbivoreBasePrefab, spawnPos, Quaternion.identity, transform);
            instance.Initialize(chosenData);
        }
    }

    private Vector2 GetValidRandomPosition(Vector2 playerPos)
    {
        Vector2 center = transform.position;
        for (int attempt = 0; attempt < 15; attempt++)
        {
            float rx = Random.Range(-spawnAreaSize.x * 0.5f, spawnAreaSize.x * 0.5f);
            float ry = Random.Range(-spawnAreaSize.y * 0.5f, spawnAreaSize.y * 0.5f);
            Vector2 candidate = center + new Vector2(rx, ry);

            if (Vector2.Distance(candidate, playerPos) >= minSafeDistanceFromPlayer)
            {
                return candidate;
            }
        }
        return center + new Vector2(spawnAreaSize.x * 0.4f, 0f);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 0.9f, 0.4f, 0.7f);
        Gizmos.DrawWireCube(transform.position, new Vector3(spawnAreaSize.x, spawnAreaSize.y, 0f));
    }
}
