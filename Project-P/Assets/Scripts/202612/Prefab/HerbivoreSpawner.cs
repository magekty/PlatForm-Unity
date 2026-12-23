using UnityEngine;

public class HerbivoreSpawner : MonoBehaviour
{
    [Header("Variant Prefabs (Rabbit, Deer, Elephant)")]
    public GameObject[] herbivoreVariantPrefabs;

    [Header("Spawn Settings")]
    public int totalSpawnCount = 15;
    public Vector2 spawnAreaSize = new Vector2(24f, 14f);
    public float minSafeDistanceFromPlayer = 4f;

    private void Start()
    {
        SpawnAllHerbivores();
    }

    public void SpawnAllHerbivores()
    {
        if (herbivoreVariantPrefabs == null || herbivoreVariantPrefabs.Length == 0)
        {
            Debug.LogWarning("[HerbivoreSpawner] 등록된 초식동물 Variant 프리팹이 없습니다.");
            return;
        }

        PlayerHuntingController player = FindFirstObjectByType<PlayerHuntingController>();
        Vector2 playerPos = player != null ? (Vector2)player.transform.position : Vector2.zero;

        for (int i = 0; i < totalSpawnCount; i++)
        {
            GameObject chosenPrefab = herbivoreVariantPrefabs[Random.Range(0, herbivoreVariantPrefabs.Length)];
            if (chosenPrefab == null) continue;

            Vector2 spawnPos = GetValidRandomPosition(playerPos);
            Instantiate(chosenPrefab, spawnPos, Quaternion.identity, transform);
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
