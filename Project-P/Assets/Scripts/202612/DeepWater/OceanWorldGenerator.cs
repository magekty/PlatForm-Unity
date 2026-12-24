using System.Collections.Generic;
using UnityEngine;

namespace DeepSeaRoguelike
{
    public class SeaweedSwayProp : MonoBehaviour
    {
        private float _swayAngleAmplitude;
        private float _swayFrequency;
        private float _phaseOffset;
        private float _baseZRotation;

        public void Initialize(float angleAmplitude, float frequency, float phaseOffset)
        {
            _swayAngleAmplitude = angleAmplitude;
            _swayFrequency = frequency;
            _phaseOffset = phaseOffset;
            _baseZRotation = transform.localEulerAngles.z;
        }

        private void Update()
        {
            float angle = _baseZRotation + Mathf.Sin((Time.time * _swayFrequency) + _phaseOffset) * _swayAngleAmplitude;
            transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    public class OceanWorldGenerator : MonoBehaviour
    {
        public static OceanWorldGenerator Instance { get; private set; }

        [Header("바다 전체 규격 설정 (World Units)")]
        [Tooltip("탐사 가능한 바다의 전체 가로 폭 (좌우 절벽 내벽 간 거리)")]
        [SerializeField] [Min(20f)] private float seaWidth = 56f;

        [Tooltip("해수면(Y=0)으로부터 해저 바닥까지의 최대 깊이 (양수 입력, 예: 340 = Y -340까지)")]
        [SerializeField] [Min(60f)] private float maxDepth = 340f;

        [Tooltip("좌우 절벽 및 해저 바닥 Collider 두께")]
        [SerializeField] [Min(2f)] private float cliffWallThickness = 12f;

        [Tooltip("출격 시작 시(Playing 전환 시) 월드를 새로 재배치할지 여부")]
        [SerializeField] private bool regenerateOnNewDive = true;

        [Header("절벽 및 환경 프롭 프리팹 (미할당 시 기본 2D 도형 자동 생성)")]
        [SerializeField] private GameObject rockPropPrefab;
        [SerializeField] private GameObject seaweedPropPrefab;

        [SerializeField] [Min(0)] private int wallRockCount = 42;
        [SerializeField] [Min(0)] private int seabedRockCount = 16;
        [SerializeField] [Min(0)] private int seaweedCount = 36;

        [Header("환경 색상 테마")]
        [SerializeField] private Color cliffColor = new Color(0.08f, 0.13f, 0.20f, 1f);
        [SerializeField] private Color rockColor = new Color(0.14f, 0.20f, 0.28f, 1f);
        [SerializeField] private Color seaweedColor = new Color(0.12f, 0.56f, 0.44f, 0.88f);

        [Header("수심 구간 경계 (Y좌표 기준)")]
        [SerializeField] private float shallowZoneMinY = -100f;
        [SerializeField] private float midZoneMinY = -250f;

        [Header("1구간: 얕은 바다 (0m ~ -100m) 스폰 설정")]
        [SerializeField] private GameObject[] shallowTreasurePrefabs;
        [SerializeField] [Min(0)] private int shallowTreasureCount = 12;

        [SerializeField] private GameObject fishSchoolPrefab;
        [SerializeField] [Min(0)] private int fishSchoolCount = 8;

        [Header("2구간: 중간 심해 (-100m ~ -250m) 스폰 설정")]
        [SerializeField] private GameObject[] midTreasurePrefabs;
        [SerializeField] [Min(0)] private int midTreasureCount = 14;

        [SerializeField] private GameObject jellyfishPrefab;
        [SerializeField] [Min(0)] private int jellyfishCount = 9;

        [SerializeField] private GameObject currentZonePrefab;
        [SerializeField] [Min(0)] private int currentZoneCount = 5;

        [Header("3구간: 깊은 심해 (-250m 이하) 스폰 설정")]
        [SerializeField] private GameObject[] deepTreasurePrefabs;
        [SerializeField] [Min(0)] private int deepTreasureCount = 12;

        [SerializeField] private GameObject minePrefab;
        [SerializeField] [Min(0)] private int mineCount = 10;

        [SerializeField] private GameObject predatorPrefab;
        [SerializeField] [Min(0)] private int predatorCount = 6;

        [Header("스폰 안전 여백 설정")]
        [SerializeField] [Min(1f)] private float horizontalWallPadding = 3.2f;
        [SerializeField] [Min(2f)] private float surfaceSpawnSafeOffset = 8.0f;

        private Transform _worldContainer;
        private GameManager _gameManager;
        private GameState _previousObservedState = GameState.Title;

        private Sprite _quadSprite;
        private Sprite _circleSprite;
        private Sprite _capsuleSprite;
        private Sprite _polygonRockSprite;

        private readonly List<Vector2> _usedSpawnPositions = new List<Vector2>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            CreateProceduralSprites();
        }

        private void OnEnable()
        {
            BindGameManager();
        }

        private void Start()
        {
            BindGameManager();
            GenerateOceanWorld();
        }

        private void OnDisable()
        {
            UnbindGameManager();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void BindGameManager()
        {
            if (_gameManager != null)
            {
                return;
            }

            _gameManager = GameManager.Instance != null
                ? GameManager.Instance
                : FindFirstObjectByType<GameManager>();

            if (_gameManager != null)
            {
                _previousObservedState = _gameManager.CurrentState;
                _gameManager.OnStateChanged += HandleGameStateChanged;
            }
        }

        private void UnbindGameManager()
        {
            if (_gameManager == null)
            {
                return;
            }

            _gameManager.OnStateChanged -= HandleGameStateChanged;
            _gameManager = null;
        }

        private void HandleGameStateChanged(GameState newState)
        {
            if (regenerateOnNewDive && newState == GameState.Playing && _previousObservedState != GameState.Paused)
            {
                GenerateOceanWorld();
            }

            _previousObservedState = newState;
        }

        public void GenerateOceanWorld()
        {
            ClearExistingWorld();
            _usedSpawnPositions.Clear();

            GameObject root = new GameObject("GeneratedOceanWorld");
            root.transform.SetParent(transform, false);
            _worldContainer = root.transform;

            BuildCliffWallsAndSeabed();
            SpawnEnvironmentProps();
            SpawnShallowZoneEntities();
            SpawnMidZoneEntities();
            SpawnDeepZoneEntities();
        }

        private void ClearExistingWorld()
        {
            if (_worldContainer != null)
            {
                Destroy(_worldContainer.gameObject);
                _worldContainer = null;
            }

            Transform existing = transform.Find("GeneratedOceanWorld");
            if (existing != null)
            {
                Destroy(existing.gameObject);
            }
        }

        #region 1. Cliffs & Environment Props

        private void BuildCliffWallsAndSeabed()
        {
            Transform envFolder = CreateSubFolder("Environment_Cliffs");
            float halfWidth = seaWidth * 0.5f;
            float totalWallHeight = maxDepth + cliffWallThickness + 20f;
            float wallCenterY = (-maxDepth * 0.5f) + 5f;

            // Left Cliff Wall
            CreateSolidWall(
                "LeftCliffWall",
                envFolder,
                new Vector2(-halfWidth - (cliffWallThickness * 0.5f), wallCenterY),
                new Vector2(cliffWallThickness, totalWallHeight),
                cliffColor
            );

            // Right Cliff Wall
            CreateSolidWall(
                "RightCliffWall",
                envFolder,
                new Vector2(halfWidth + (cliffWallThickness * 0.5f), wallCenterY),
                new Vector2(cliffWallThickness, totalWallHeight),
                cliffColor
            );

            // Seabed Floor
            CreateSolidWall(
                "SeabedFloor",
                envFolder,
                new Vector2(0f, -maxDepth - (cliffWallThickness * 0.5f)),
                new Vector2(seaWidth + (cliffWallThickness * 2f), cliffWallThickness),
                cliffColor
            );
        }

        private void CreateSolidWall(string objName, Transform parent, Vector2 position, Vector2 size, Color color)
        {
            GameObject wallObj = new GameObject(objName);
            wallObj.transform.SetParent(parent, false);
            wallObj.transform.position = new Vector3(position.x, position.y, 0f);

            BoxCollider2D box = wallObj.AddComponent<BoxCollider2D>();
            box.size = Vector2.one;

            SpriteRenderer sr = wallObj.AddComponent<SpriteRenderer>();
            sr.sprite = _quadSprite;
            sr.color = color;
            sr.sortingOrder = -2;
            wallObj.transform.localScale = new Vector3(size.x, size.y, 1f);
        }

        private void SpawnEnvironmentProps()
        {
            Transform propFolder = CreateSubFolder("Environment_Props");
            float halfWidth = seaWidth * 0.5f;

            // Rocks mounted along left and right cliff faces
            for (int i = 0; i < wallRockCount; i++)
            {
                bool isLeft = (i % 2 == 0);
                float y = Random.Range(-maxDepth + 3f, -4f);
                float scale = Random.Range(1.2f, 3.8f);
                float xOffset = isLeft ? (-halfWidth + scale * 0.25f) : (halfWidth - scale * 0.25f);
                Vector2 pos = new Vector2(xOffset, y);

                SpawnRockProp(propFolder, pos, scale, Random.Range(0f, 360f));
            }

            // Rocks scattered along the seabed floor
            for (int i = 0; i < seabedRockCount; i++)
            {
                float x = Random.Range(-halfWidth + 2f, halfWidth - 2f);
                float scale = Random.Range(1.5f, 4.2f);
                Vector2 pos = new Vector2(x, -maxDepth + (scale * 0.22f));

                SpawnRockProp(propFolder, pos, scale, Random.Range(-25f, 25f));
            }

            // Swaying Seaweed props on cliff ledges and seabed
            for (int i = 0; i < seaweedCount; i++)
            {
                bool onSeabed = (i < seaweedCount / 2);
                Vector2 pos;
                float tiltZ = 0f;

                if (onSeabed)
                {
                    float x = Random.Range(-halfWidth + 1.5f, halfWidth - 1.5f);
                    pos = new Vector2(x, -maxDepth);
                }
                else
                {
                    bool isLeft = (Random.value >= 0.5f);
                    float y = Random.Range(-maxDepth + 4f, -6f);
                    pos = new Vector2(isLeft ? -halfWidth : halfWidth, y);
                    tiltZ = isLeft ? -35f : 35f;
                }

                SpawnSeaweedProp(propFolder, pos, tiltZ);
            }
        }

        private void SpawnRockProp(Transform parent, Vector2 pos, float scale, float rotZ)
        {
            GameObject rockObj;
            if (rockPropPrefab != null)
            {
                rockObj = Instantiate(rockPropPrefab, new Vector3(pos.x, pos.y, 0f), Quaternion.Euler(0f, 0f, rotZ), parent);
                rockObj.transform.localScale = Vector3.one * scale;
            }
            else
            {
                rockObj = new GameObject("RockProp");
                rockObj.transform.SetParent(parent, false);
                rockObj.transform.position = new Vector3(pos.x, pos.y, 0f);
                rockObj.transform.rotation = Quaternion.Euler(0f, 0f, rotZ);
                rockObj.transform.localScale = new Vector3(scale, scale * Random.Range(0.7f, 1.15f), 1f);

                SpriteRenderer sr = rockObj.AddComponent<SpriteRenderer>();
                sr.sprite = _polygonRockSprite;
                sr.color = rockColor;
                sr.sortingOrder = -1;

                CircleCollider2D col = rockObj.AddComponent<CircleCollider2D>();
                col.radius = 0.42f;
            }
        }

        private void SpawnSeaweedProp(Transform parent, Vector2 basePos, float baseTiltZ)
        {
            GameObject weedObj;
            float heightScale = Random.Range(1.6f, 3.4f);

            if (seaweedPropPrefab != null)
            {
                weedObj = Instantiate(seaweedPropPrefab, new Vector3(basePos.x, basePos.y, 0f), Quaternion.Euler(0f, 0f, baseTiltZ), parent);
            }
            else
            {
                weedObj = new GameObject("SeaweedProp");
                weedObj.transform.SetParent(parent, false);
                weedObj.transform.position = new Vector3(basePos.x, basePos.y, 0f);
                weedObj.transform.rotation = Quaternion.Euler(0f, 0f, baseTiltZ);

                GameObject blade = new GameObject("CapsuleBlade");
                blade.transform.SetParent(weedObj.transform, false);
                blade.transform.localPosition = new Vector3(0f, heightScale * 0.5f, 0f);
                blade.transform.localScale = new Vector3(0.32f, heightScale, 1f);

                SpriteRenderer sr = blade.AddComponent<SpriteRenderer>();
                sr.sprite = _capsuleSprite;
                sr.color = seaweedColor;
                sr.sortingOrder = -1;
            }

            SeaweedSwayProp sway = weedObj.GetComponent<SeaweedSwayProp>();
            if (sway == null)
            {
                sway = weedObj.AddComponent<SeaweedSwayProp>();
            }
            sway.Initialize(Random.Range(6f, 14f), Random.Range(1.2f, 2.4f), Random.Range(0f, Mathf.PI * 2f));
        }

        #endregion

        #region 2. Depth-Zone Spawning (Shallow, Mid, Deep)

        private void SpawnShallowZoneEntities()
        {
            Transform folder = CreateSubFolder("Zone1_Shallow_0_to_100");
            float topY = -Mathf.Abs(surfaceSpawnSafeOffset);
            float bottomY = Mathf.Max(-maxDepth + 4f, shallowZoneMinY);

            if (topY <= bottomY)
            {
                return;
            }

            // Light Treasures
            for (int i = 0; i < shallowTreasureCount; i++)
            {
                Vector2 pos = GetNonOverlappingRandomPosition(topY, bottomY, 2.2f);
                GameObject prefab = PickRandomPrefab(shallowTreasurePrefabs);
                if (prefab != null)
                {
                    Instantiate(prefab, pos, Quaternion.identity, folder);
                }
                else
                {
                    CreateFallbackTreasure(folder, pos, "진주 조개", Random.Range(2.0f, 5.5f), Random.Range(45, 95), new Color(0.95f, 0.92f, 0.72f, 1f), 0.65f);
                }
            }

            // Fish Schools
            for (int i = 0; i < fishSchoolCount; i++)
            {
                Vector2 pos = GetNonOverlappingRandomPosition(topY, bottomY, 3.5f);
                if (fishSchoolPrefab != null)
                {
                    Instantiate(fishSchoolPrefab, pos, Quaternion.identity, folder);
                }
                else
                {
                    CreateFallbackMarineLife(folder, pos, LifeType.FishSchool);
                }
            }
        }

        private void SpawnMidZoneEntities()
        {
            Transform folder = CreateSubFolder("Zone2_Mid_100_to_250");
            float topY = shallowZoneMinY;
            float bottomY = Mathf.Max(-maxDepth + 4f, midZoneMinY);

            if (topY <= bottomY)
            {
                return;
            }

            // Medium Weight / Value Treasures
            for (int i = 0; i < midTreasureCount; i++)
            {
                Vector2 pos = GetNonOverlappingRandomPosition(topY, bottomY, 2.5f);
                GameObject prefab = PickRandomPrefab(midTreasurePrefabs);
                if (prefab != null)
                {
                    Instantiate(prefab, pos, Quaternion.identity, folder);
                }
                else
                {
                    CreateFallbackTreasure(folder, pos, "침몰선 은괴 상자", Random.Range(8.0f, 16.0f), Random.Range(140, 260), new Color(0.55f, 0.86f, 0.96f, 1f), 0.85f);
                }
            }

            // Jellyfish
            for (int i = 0; i < jellyfishCount; i++)
            {
                Vector2 pos = GetNonOverlappingRandomPosition(topY, bottomY, 3.5f);
                if (jellyfishPrefab != null)
                {
                    Instantiate(jellyfishPrefab, pos, Quaternion.identity, folder);
                }
                else
                {
                    CreateFallbackMarineLife(folder, pos, LifeType.Jellyfish);
                }
            }

            // Current Zones
            for (int i = 0; i < currentZoneCount; i++)
            {
                Vector2 pos = GetNonOverlappingRandomPosition(topY, bottomY, 5.0f);
                if (currentZonePrefab != null)
                {
                    Instantiate(currentZonePrefab, pos, Quaternion.identity, folder);
                }
                else
                {
                    CreateFallbackCurrentZone(folder, pos);
                }
            }
        }

        private void SpawnDeepZoneEntities()
        {
            Transform folder = CreateSubFolder("Zone3_Deep_Below_250");
            float topY = midZoneMinY;
            float bottomY = -maxDepth + 5f;

            if (topY <= bottomY)
            {
                return;
            }

            // Heavy Rare Treasures
            for (int i = 0; i < deepTreasureCount; i++)
            {
                Vector2 pos = GetNonOverlappingRandomPosition(topY, bottomY, 2.8f);
                GameObject prefab = PickRandomPrefab(deepTreasurePrefabs);
                if (prefab != null)
                {
                    Instantiate(prefab, pos, Quaternion.identity, folder);
                }
                else
                {
                    CreateFallbackTreasure(folder, pos, "심연의 황금 코어", Random.Range(18.0f, 32.0f), Random.Range(350, 620), new Color(1.0f, 0.76f, 0.18f, 1f), 1.05f);
                }
            }

            // Floating Mines
            for (int i = 0; i < mineCount; i++)
            {
                Vector2 pos = GetNonOverlappingRandomPosition(topY, bottomY, 3.5f);
                if (minePrefab != null)
                {
                    Instantiate(minePrefab, pos, Quaternion.identity, folder);
                }
                else
                {
                    CreateFallbackMine(folder, pos);
                }
            }

            // Deep Sea Predators
            for (int i = 0; i < predatorCount; i++)
            {
                Vector2 pos = GetNonOverlappingRandomPosition(topY, bottomY, 4.5f);
                if (predatorPrefab != null)
                {
                    Instantiate(predatorPrefab, pos, Quaternion.identity, folder);
                }
                else
                {
                    CreateFallbackPredator(folder, pos);
                }
            }
        }

        #endregion

        #region Fallback Entity Builders & Spatial Helpers

        private void CreateFallbackTreasure(Transform parent, Vector2 pos, string itemName, float weight, int gold, Color tint, float scale)
        {
            GameObject obj = new GameObject("Treasure_" + itemName);
            obj.transform.SetParent(parent, false);
            obj.transform.position = new Vector3(pos.x, pos.y, 0f);
            obj.transform.localScale = Vector3.one * scale;

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = _polygonRockSprite;
            sr.color = tint;
            sr.sortingOrder = 1;

            CircleCollider2D col = obj.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.55f;

            TreasureItem treasure = obj.AddComponent<TreasureItem>();
            treasure.ConfigureTreasure(itemName, weight, gold, tint);
        }

        private void CreateFallbackMarineLife(Transform parent, Vector2 pos, LifeType type)
        {
            GameObject obj = new GameObject("MarineLife_" + type);
            obj.transform.SetParent(parent, false);
            obj.transform.position = new Vector3(pos.x, pos.y, 0f);

            CircleCollider2D col = obj.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = type == LifeType.FishSchool ? 1.2f : 0.85f;

            MarineLife life = obj.AddComponent<MarineLife>();
            if (type == LifeType.FishSchool)
            {
                life.ConfigureAsFishSchool(Random.Range(4.5f, 7.5f), Random.Range(2.0f, 3.0f), 5.5f);
            }
            else
            {
                life.ConfigureAsJellyfish(Random.Range(2.0f, 2.8f), 3.2f, 2.0f);
            }
        }

        private void CreateFallbackCurrentZone(Transform parent, Vector2 pos)
        {
            GameObject obj = new GameObject("Hazard_CurrentZone");
            obj.transform.SetParent(parent, false);
            obj.transform.position = new Vector3(pos.x, pos.y, 0f);

            Vector2 zoneSize = new Vector2(Random.Range(7f, 11f), Random.Range(3.5f, 5.5f));
            BoxCollider2D box = obj.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = zoneSize;

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = _quadSprite;
            sr.color = new Color(0.20f, 0.72f, 0.95f, 0.16f);
            sr.sortingOrder = -1;
            obj.transform.localScale = new Vector3(zoneSize.x, zoneSize.y, 1f);

            Vector2 dir = Random.value >= 0.5f ? Vector2.right : Vector2.left;
            HazardObstacle hazard = obj.AddComponent<HazardObstacle>();
            hazard.ConfigureCurrentZone(dir, Random.Range(15f, 22f));
        }

        private void CreateFallbackMine(Transform parent, Vector2 pos)
        {
            GameObject obj = new GameObject("Hazard_Mine");
            obj.transform.SetParent(parent, false);
            obj.transform.position = new Vector3(pos.x, pos.y, 0f);
            obj.transform.localScale = Vector3.one * 1.15f;

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = _circleSprite;
            sr.color = new Color(0.88f, 0.22f, 0.22f, 1f);
            sr.sortingOrder = 2;

            CircleCollider2D col = obj.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.5f;

            HazardObstacle hazard = obj.AddComponent<HazardObstacle>();
            hazard.ConfigureMine(28f, 14f, true);
        }

        private void CreateFallbackPredator(Transform parent, Vector2 pos)
        {
            GameObject obj = new GameObject("Hazard_Predator");
            obj.transform.SetParent(parent, false);
            obj.transform.position = new Vector3(pos.x, pos.y, 0f);
            obj.transform.localScale = new Vector3(1.8f, 0.95f, 1f);

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = _capsuleSprite;
            sr.color = new Color(0.75f, 0.16f, 0.36f, 1f);
            sr.sortingOrder = 2;

            CapsuleCollider2D col = obj.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Horizontal;
            col.size = new Vector2(1.0f, 0.85f);

            HazardObstacle hazard = obj.AddComponent<HazardObstacle>();
            hazard.ConfigurePredator(11.5f, 5.4f, 18f, 10f);
        }

        private Vector2 GetNonOverlappingRandomPosition(float topY, float bottomY, float minSpacing)
        {
            float halfWidth = (seaWidth * 0.5f) - horizontalWallPadding;
            float minX = -halfWidth;
            float maxX = halfWidth;

            Vector2 candidate = new Vector2(Random.Range(minX, maxX), Random.Range(bottomY, topY));
            float sqrSpacing = minSpacing * minSpacing;

            for (int attempt = 0; attempt < 15; attempt++)
            {
                candidate = new Vector2(Random.Range(minX, maxX), Random.Range(bottomY, topY));
                bool overlaps = false;

                for (int i = 0; i < _usedSpawnPositions.Count; i++)
                {
                    if ((_usedSpawnPositions[i] - candidate).sqrMagnitude < sqrSpacing)
                    {
                        overlaps = true;
                        break;
                    }
                }

                if (!overlaps)
                {
                    break;
                }
            }

            _usedSpawnPositions.Add(candidate);
            return candidate;
        }

        private GameObject PickRandomPrefab(GameObject[] pool)
        {
            if (pool == null || pool.Length == 0)
            {
                return null;
            }

            int idx = Random.Range(0, pool.Length);
            return pool[idx];
        }

        private Transform CreateSubFolder(string folderName)
        {
            GameObject folder = new GameObject(folderName);
            folder.transform.SetParent(_worldContainer, false);
            return folder.transform;
        }

        private void CreateProceduralSprites()
        {
            // Quad
            Texture2D quadTex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] whitePixels = new Color[16];
            for (int i = 0; i < 16; i++) whitePixels[i] = Color.white;
            quadTex.SetPixels(whitePixels);
            quadTex.Apply();
            _quadSprite = Sprite.Create(quadTex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);

            // Circle
            int size = 48;
            Texture2D circleTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color clear = new Color(1f, 1f, 1f, 0f);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float radius = size * 0.48f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool inside = Vector2.Distance(new Vector2(x, y), center) <= radius;
                    circleTex.SetPixel(x, y, inside ? Color.white : clear);
                }
            }
            circleTex.Apply();
            _circleSprite = Sprite.Create(circleTex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);

            // Capsule (Vertical)
            int capW = 32;
            int capH = 64;
            Texture2D capTex = new Texture2D(capW, capH, TextureFormat.RGBA32, false);
            float capR = capW * 0.46f;
            Vector2 topC = new Vector2(capW * 0.5f, capH - capR - 1f);
            Vector2 botC = new Vector2(capW * 0.5f, capR + 1f);
            for (int y = 0; y < capH; y++)
            {
                for (int x = 0; x < capW; x++)
                {
                    bool inBody = (y >= botC.y && y <= topC.y) && (Mathf.Abs(x - capW * 0.5f) <= capR);
                    bool inTop = Vector2.Distance(new Vector2(x, y), topC) <= capR;
                    bool inBot = Vector2.Distance(new Vector2(x, y), botC) <= capR;
                    capTex.SetPixel(x, y, (inBody || inTop || inBot) ? Color.white : clear);
                }
            }
            capTex.Apply();
            _capsuleSprite = Sprite.Create(capTex, new Rect(0f, 0f, capW, capH), new Vector2(0.5f, 0.5f), capW);

            // Polygon Rock (Irregular Hexagon/Octagon)
            Texture2D rockTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float angle = Mathf.Atan2(p.y, p.x);
                    float facet = 1f + 0.14f * Mathf.Cos(angle * 5f) + 0.08f * Mathf.Sin(angle * 3f);
                    bool inside = p.magnitude <= (radius * 0.85f * facet);
                    rockTex.SetPixel(x, y, inside ? Color.white : clear);
                }
            }
            rockTex.Apply();
            _polygonRockSprite = Sprite.Create(rockTex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        #endregion
    }
}
