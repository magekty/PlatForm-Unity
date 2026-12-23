using System.Collections.Generic;
using UnityEngine;

public class HuntingJuiceFX : MonoBehaviour
{
    [Header("Feature Toggles")]
    public bool enableAlertPopups = true;
    public bool enableFootprintsAndDust = true;
    public bool enableBulletTrailsAndFlash = true;
    public bool enableHitBurstParticles = true;

    [Header("Footprint Settings")]
    public float footprintStepDistance = 0.85f;
    public float footprintLifetime = 3.2f;

    private readonly Dictionary<int, TrackedAnimal> trackedAnimals = new Dictionary<int, TrackedAnimal>();
    private readonly HashSet<int> styledBullets = new HashSet<int>();
    private readonly List<FadingDecal> activeDecals = new List<FadingDecal>();
    private readonly List<AlertPopup> activePopups = new List<AlertPopup>();

    private PlayerHuntingController player;
    private EntityBiomeState playerBiomeState;
    private Vector2 lastPlayerStepPos;
    private float scanTimer;

    private static Sprite softDotSprite;
    private static Sprite exclamationSprite;
    private static Material spriteMaterial;

    private class TrackedAnimal
    {
        public HerbivoreExpanded animal;
        public HerbivoreExpanded.AIState lastState;
        public Vector3 lastPosition;
        public Vector2 lastStepPosition;
        public Color cachedColor;
        public bool isFlying;
    }

    private class FadingDecal
    {
        public GameObject obj;
        public SpriteRenderer renderer;
        public Color baseColor;
        public float elapsed;
        public float duration;
    }

    private class AlertPopup
    {
        public GameObject obj;
        public SpriteRenderer renderer;
        public Transform followTarget;
        public Vector3 baseOffset;
        public float elapsed;
        public float duration;
    }

    private void Awake()
    {
        EnsureSprites();
    }

    private void Start()
    {
        player = FindFirstObjectByType<PlayerHuntingController>();
        if (player != null)
        {
            playerBiomeState = player.GetComponent<EntityBiomeState>();
            lastPlayerStepPos = player.transform.position;
        }
    }

    private void Update()
    {
        scanTimer -= Time.deltaTime;
        if (scanTimer <= 0f)
        {
            scanTimer = 0.08f;
            ScanAnimalsAndBullets();
        }

        UpdatePlayerFootprints();
        UpdateAnimalStatesAndTrails();
        UpdateDecalsAndPopups();
    }

    private void ScanAnimalsAndBullets()
    {
        // 1. 새로 스폰된 초식동물 등록
        HerbivoreExpanded[] animals = FindObjectsByType<HerbivoreExpanded>(FindObjectsSortMode.None);
        for (int i = 0; i < animals.Length; i++)
        {
            HerbivoreExpanded a = animals[i];
            if (a == null) continue;

            int id = a.GetInstanceID();
            if (!trackedAnimals.ContainsKey(id))
            {
                trackedAnimals[id] = new TrackedAnimal
                {
                    animal = a,
                    lastState = a.CurrentState,
                    lastPosition = a.transform.position,
                    lastStepPosition = a.transform.position,
                    cachedColor = a.data != null ? a.data.bodyColor : Color.white,
                    isFlying = a.data != null && a.data.isFlying
                };
            }
        }

        // 2. 새로 발사된 총알에 궤적(TrailRenderer) 및 총구 섬광 추가
        if (enableBulletTrailsAndFlash)
        {
            HuntingBullet[] bullets = FindObjectsByType<HuntingBullet>(FindObjectsSortMode.None);
            for (int i = 0; i < bullets.Length; i++)
            {
                HuntingBullet b = bullets[i];
                if (b == null) continue;

                int id = b.GetInstanceID();
                if (styledBullets.Add(id))
                {
                    AttachBulletTrail(b.gameObject);
                    SpawnMuzzleFlash(b.transform.position);
                }
            }
        }
    }

    private void UpdatePlayerFootprints()
    {
        if (!enableFootprintsAndDust || player == null) return;

        if (playerBiomeState == null)
        {
            playerBiomeState = player.GetComponent<EntityBiomeState>();
        }

        Vector2 currentPos = player.transform.position;
        if (Vector2.Distance(currentPos, lastPlayerStepPos) >= footprintStepDistance)
        {
            lastPlayerStepPos = currentPos;
            BiomeManager.BiomeType biome = playerBiomeState != null && playerBiomeState.HasActiveZone
                ? playerBiomeState.CurrentZoneBiome
                : BiomeManager.BiomeType.Grassland;

            if (biome == BiomeManager.BiomeType.Desert || biome == BiomeManager.BiomeType.Ice || biome == BiomeManager.BiomeType.Wetland)
            {
                Color stepColor = GetBiomeStepColor(biome);
                SpawnFootprintDecal(currentPos, stepColor, 0.24f);
            }
        }
    }

    private void UpdateAnimalStatesAndTrails()
    {
        List<int> deadIds = null;

        foreach (var kvp in trackedAnimals)
        {
            TrackedAnimal entry = kvp.Value;

            // 동물이 파괴(처치)되었을 때 명중 파편 버스트 생성
            if (entry.animal == null)
            {
                if (enableHitBurstParticles)
                {
                    SpawnBurstParticles(entry.lastPosition, entry.cachedColor, 16, 4.5f);
                }
                if (deadIds == null) deadIds = new List<int>();
                deadIds.Add(kvp.Key);
                continue;
            }

            HerbivoreExpanded a = entry.animal;
            entry.lastPosition = a.transform.position;
            if (a.data != null)
            {
                entry.cachedColor = a.data.bodyColor;
                entry.isFlying = a.data.isFlying;
            }

            // 상태 변화 감지 -> 경계(!) 팝업 출력
            if (enableAlertPopups && a.CurrentState != entry.lastState)
            {
                if (a.CurrentState == HerbivoreExpanded.AIState.Flee)
                {
                    SpawnAlertPopup(a.transform, new Color(1f, 0.88f, 0.15f, 1f));
                }
                else if (a.CurrentState == HerbivoreExpanded.AIState.Charge)
                {
                    SpawnAlertPopup(a.transform, new Color(1f, 0.22f, 0.22f, 1f));
                }
            }
            entry.lastState = a.CurrentState;

            // 지상 동물 발자국 및 도주 먼지 생성
            if (enableFootprintsAndDust && !entry.isFlying)
            {
                Vector2 curPos = a.transform.position;
                float stepDist = a.CurrentState == HerbivoreExpanded.AIState.Flee || a.CurrentState == HerbivoreExpanded.AIState.Charge
                    ? footprintStepDistance * 0.7f
                    : footprintStepDistance;

                if (Vector2.Distance(curPos, entry.lastStepPosition) >= stepDist)
                {
                    entry.lastStepPosition = curPos;

                    EntityBiomeState zoneState = a.GetComponent<EntityBiomeState>();
                    BiomeManager.BiomeType biome = zoneState != null && zoneState.HasActiveZone
                        ? zoneState.CurrentZoneBiome
                        : BiomeManager.BiomeType.Grassland;

                    if (biome == BiomeManager.BiomeType.Desert || biome == BiomeManager.BiomeType.Ice || biome == BiomeManager.BiomeType.Wetland)
                    {
                        float scale = a.data != null ? Mathf.Clamp(a.data.bodyScale * 0.22f, 0.16f, 0.42f) : 0.22f;
                        SpawnFootprintDecal(curPos, GetBiomeStepColor(biome), scale);
                    }
                    else if (a.CurrentState == HerbivoreExpanded.AIState.Flee || a.CurrentState == HerbivoreExpanded.AIState.Charge)
                    {
                        // 초원에서 전력 질주할 때는 연한 흙먼지 궤적 남김
                        SpawnFootprintDecal(curPos, new Color(0.75f, 0.72f, 0.60f, 0.4f), 0.28f);
                    }
                }
            }
        }

        if (deadIds != null)
        {
            for (int i = 0; i < deadIds.Count; i++)
            {
                trackedAnimals.Remove(deadIds[i]);
            }
        }
    }

    private void UpdateDecalsAndPopups()
    {
        for (int i = activeDecals.Count - 1; i >= 0; i--)
        {
            FadingDecal d = activeDecals[i];
            d.elapsed += Time.deltaTime;
            if (d.elapsed >= d.duration || d.obj == null)
            {
                if (d.obj != null) Destroy(d.obj);
                activeDecals.RemoveAt(i);
                continue;
            }

            float t = d.elapsed / d.duration;
            Color c = d.baseColor;
            c.a = Mathf.Lerp(d.baseColor.a, 0f, t);
            d.renderer.color = c;
        }

        for (int i = activePopups.Count - 1; i >= 0; i--)
        {
            AlertPopup p = activePopups[i];
            p.elapsed += Time.deltaTime;
            if (p.elapsed >= p.duration || p.obj == null)
            {
                if (p.obj != null) Destroy(p.obj);
                activePopups.RemoveAt(i);
                continue;
            }

            float t = p.elapsed / p.duration;
            float bounce = Mathf.Sin(Mathf.Clamp01(t * 2.5f) * Mathf.PI) * 0.35f;
            if (p.followTarget != null)
            {
                p.obj.transform.position = p.followTarget.position + p.baseOffset + new Vector3(0f, bounce, 0f);
            }

            Color c = p.renderer.color;
            c.a = t > 0.65f ? Mathf.Lerp(1f, 0f, (t - 0.65f) / 0.35f) : 1f;
            p.renderer.color = c;
        }
    }

    private void AttachBulletTrail(GameObject bulletObj)
    {
        if (bulletObj.GetComponent<TrailRenderer>() != null) return;

        TrailRenderer trail = bulletObj.AddComponent<TrailRenderer>();
        trail.time = 0.14f;
        trail.startWidth = 0.14f;
        trail.endWidth = 0.01f;
        trail.material = spriteMaterial;
        trail.sortingOrder = 8;

        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.92f, 0.45f), 0f), new GradientColorKey(new Color(1f, 0.55f, 0.15f), 1f) },
            new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        trail.colorGradient = grad;
    }

    private void SpawnMuzzleFlash(Vector3 pos)
    {
        GameObject flash = new GameObject("MuzzleFlash");
        flash.transform.SetParent(transform, false);
        flash.transform.position = pos;
        flash.transform.localScale = Vector3.one * 0.55f;

        SpriteRenderer sr = flash.AddComponent<SpriteRenderer>();
        sr.sprite = softDotSprite;
        sr.color = new Color(1f, 0.95f, 0.6f, 0.9f);
        sr.sortingOrder = 11;

        activeDecals.Add(new FadingDecal
        {
            obj = flash,
            renderer = sr,
            baseColor = sr.color,
            elapsed = 0f,
            duration = 0.07f
        });
    }

    private void SpawnFootprintDecal(Vector2 pos, Color color, float scale)
    {
        GameObject decal = new GameObject("Footprint");
        decal.transform.SetParent(transform, false);
        decal.transform.position = new Vector3(pos.x, pos.y, 0f);
        decal.transform.localScale = new Vector3(scale, scale * 0.7f, 1f);

        SpriteRenderer sr = decal.AddComponent<SpriteRenderer>();
        sr.sprite = softDotSprite;
        sr.color = color;
        sr.sortingOrder = -3; // 바닥 위, 조형물 및 동물 아래

        activeDecals.Add(new FadingDecal
        {
            obj = decal,
            renderer = sr,
            baseColor = color,
            elapsed = 0f,
            duration = footprintLifetime
        });
    }

    private void SpawnAlertPopup(Transform target, Color color)
    {
        float yOffset = target.localScale.y * 0.65f + 0.45f;
        GameObject popup = new GameObject("AlertPopup");
        popup.transform.SetParent(transform, false);
        popup.transform.position = target.position + new Vector3(0f, yOffset, 0f);
        popup.transform.localScale = Vector3.one * 0.65f;

        SpriteRenderer sr = popup.AddComponent<SpriteRenderer>();
        sr.sprite = exclamationSprite;
        sr.color = color;
        sr.sortingOrder = 16;

        activePopups.Add(new AlertPopup
        {
            obj = popup,
            renderer = sr,
            followTarget = target,
            baseOffset = new Vector3(0f, yOffset, 0f),
            elapsed = 0f,
            duration = 0.85f
        });
    }

    private void SpawnBurstParticles(Vector3 pos, Color color, int count, float speed)
    {
        GameObject burstObj = new GameObject("HitBurst");
        burstObj.transform.SetParent(transform, false);
        burstObj.transform.position = pos;

        ParticleSystem ps = burstObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.26f);
        main.startColor = color;
        main.stopAction = ParticleSystemStopAction.Destroy;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.2f;

        ParticleSystemRenderer renderer = burstObj.GetComponent<ParticleSystemRenderer>();
        renderer.material = spriteMaterial;
        renderer.sortingOrder = 13;

        ps.Play();
    }

    private Color GetBiomeStepColor(BiomeManager.BiomeType biome)
    {
        return biome switch
        {
            BiomeManager.BiomeType.Desert => new Color(0.55f, 0.43f, 0.24f, 0.55f),
            BiomeManager.BiomeType.Ice => new Color(0.45f, 0.68f, 0.84f, 0.55f),
            BiomeManager.BiomeType.Wetland => new Color(0.10f, 0.22f, 0.30f, 0.50f),
            _ => new Color(0.2f, 0.2f, 0.2f, 0.35f)
        };
    }

    private static void EnsureSprites()
    {
        if (spriteMaterial == null)
        {
            Shader s = Shader.Find("Sprites/Default");
            if (s != null) spriteMaterial = new Material(s);
        }

        if (softDotSprite == null)
        {
            int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = (size - 1) * 0.5f;
            float r = size * 0.48f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    float a = Mathf.Clamp01(1f - (d / r));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            softDotSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        if (exclamationSprite == null)
        {
            int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isBar = (x >= 13 && x <= 18) && (y >= 11 && y <= 28);
                    bool isDot = (x >= 13 && x <= 18) && (y >= 3 && y <= 7);
                    tex.SetPixel(x, y, (isBar || isDot) ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            exclamationSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
