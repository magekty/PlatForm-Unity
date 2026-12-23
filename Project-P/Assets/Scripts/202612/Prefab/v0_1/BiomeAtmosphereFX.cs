using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class BiomeAtmosphereFX : MonoBehaviour
{
    [Header("Cloud Shadow Settings")]
    public int cloudCount = 6;
    public float cloudMinSpeed = 0.6f;
    public float cloudMaxSpeed = 1.4f;
    public Vector2 cloudDirection = new Vector2(1f, -0.25f);
    [Range(0.05f, 0.45f)]
    public float cloudShadowAlpha = 0.16f;
    public Vector2 cloudScaleRange = new Vector2(9f, 16f);

    [Header("Ambient Biome Particles")]
    public bool enableBiomeParticles = true;
    public int maxParticlesPerBiome = 45;

    private readonly List<CloudInstance> clouds = new List<CloudInstance>();
    private float mapWidth = 48f;
    private float mapHeight = 28f;

    private static Sprite softCircleSprite;
    private static Material defaultSpriteMaterial;

    private class CloudInstance
    {
        public Transform transform;
        public float speed;
        public float halfWidth;
    }

    private void Start()
    {
        SyncMapBounds();
        EnsureResources();
        SpawnCloudShadows();

        if (enableBiomeParticles)
        {
            CreateAllBiomeParticleSystems();
        }
    }

    private void SyncMapBounds()
    {
        FourBiomeMapGenerator mapGen = FindFirstObjectByType<FourBiomeMapGenerator>();
        if (mapGen != null)
        {
            mapWidth = mapGen.mapWidth;
            mapHeight = mapGen.mapHeight;
        }
    }

    private void Update()
    {
        if (clouds.Count == 0) return;

        Vector2 dir = cloudDirection.sqrMagnitude > 0.001f ? cloudDirection.normalized : Vector2.right;
        float limitX = mapWidth * 0.5f + 12f;
        float limitY = mapHeight * 0.5f + 8f;

        for (int i = 0; i < clouds.Count; i++)
        {
            CloudInstance c = clouds[i];
            if (c.transform == null) continue;

            c.transform.position += (Vector3)(dir * (c.speed * Time.deltaTime));
            Vector3 pos = c.transform.position;

            if (pos.x - c.halfWidth > limitX)
            {
                pos.x = -limitX - c.halfWidth;
                pos.y = Random.Range(-limitY * 0.85f, limitY * 0.85f);
                c.transform.position = pos;
            }
            else if (pos.x + c.halfWidth < -limitX)
            {
                pos.x = limitX + c.halfWidth;
                pos.y = Random.Range(-limitY * 0.85f, limitY * 0.85f);
                c.transform.position = pos;
            }
        }
    }

    private void SpawnCloudShadows()
    {
        GameObject cloudRoot = new GameObject("CloudShadows");
        cloudRoot.transform.SetParent(transform, false);

        float halfW = mapWidth * 0.5f + 8f;
        float halfH = mapHeight * 0.5f;

        for (int i = 0; i < cloudCount; i++)
        {
            GameObject cloudObj = new GameObject($"CloudShadow_{i + 1}");
            cloudObj.transform.SetParent(cloudRoot.transform, false);

            float scaleX = Random.Range(cloudScaleRange.x, cloudScaleRange.y);
            float scaleY = scaleX * Random.Range(0.55f, 0.75f);
            cloudObj.transform.localScale = new Vector3(scaleX, scaleY, 1f);
            cloudObj.transform.position = new Vector3(
                Random.Range(-halfW, halfW),
                Random.Range(-halfH, halfH),
                0f
            );

            SpriteRenderer sr = cloudObj.AddComponent<SpriteRenderer>();
            sr.sprite = softCircleSprite;
            sr.color = new Color(0.04f, 0.06f, 0.1f, cloudShadowAlpha);
            sr.sortingOrder = 15;

            clouds.Add(new CloudInstance
            {
                transform = cloudObj.transform,
                speed = Random.Range(cloudMinSpeed, cloudMaxSpeed),
                halfWidth = scaleX * 0.5f
            });
        }
    }

    private void CreateAllBiomeParticleSystems()
    {
        GameObject fxRoot = new GameObject("BiomeAmbientParticles");
        fxRoot.transform.SetParent(transform, false);

        float quadW = mapWidth * 0.5f;
        float quadH = mapHeight * 0.5f;

        // 1. 좌상단 초원: 은은한 꽃가루 입자
        CreateQuadrantParticles(
            fxRoot.transform, "FX_Grassland_Pollen",
            new Vector2(-quadW * 0.5f, quadH * 0.5f), new Vector2(quadW, quadH),
            new Color(0.85f, 1.0f, 0.55f, 0.55f),
            new Vector2(0.08f, 0.16f), 0.4f, 6.0f, 5f
        );

        // 2. 우상단 사막: 바람에 날리는 모래 먼지
        CreateQuadrantParticles(
            fxRoot.transform, "FX_Desert_SandDust",
            new Vector2(quadW * 0.5f, quadH * 0.5f), new Vector2(quadW, quadH),
            new Color(0.96f, 0.84f, 0.58f, 0.5f),
            new Vector2(0.10f, 0.22f), 1.6f, 4.5f, 8f
        );

        // 3. 좌하단 얼음: 천천히 흩날리는 눈송이
        CreateQuadrantParticles(
            fxRoot.transform, "FX_Ice_Snowflakes",
            new Vector2(-quadW * 0.5f, -quadH * 0.5f), new Vector2(quadW, quadH),
            new Color(0.95f, 0.99f, 1.0f, 0.85f),
            new Vector2(0.10f, 0.20f), 0.9f, 5.5f, 9f
        );

        // 4. 우하단 습지: 반짝이는 반딧불이/물방울
        CreateQuadrantParticles(
            fxRoot.transform, "FX_Wetland_Fireflies",
            new Vector2(quadW * 0.5f, -quadH * 0.5f), new Vector2(quadW, quadH),
            new Color(0.45f, 0.95f, 0.85f, 0.65f),
            new Vector2(0.09f, 0.18f), 0.35f, 5.0f, 6f
        );
    }

    private void CreateQuadrantParticles(
        Transform parent, string objName, Vector2 center, Vector2 boxSize,
        Color color, Vector2 sizeRange, float speed, float lifetime, float emissionRate)
    {
        GameObject psObj = new GameObject(objName);
        psObj.transform.SetParent(parent, false);
        psObj.transform.position = new Vector3(center.x, center.y, 0f);

        ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = lifetime;
        main.startSpeed = speed;
        main.startSize = new ParticleSystem.MinMaxCurve(sizeRange.x, sizeRange.y);
        main.startColor = color;
        main.maxParticles = maxParticlesPerBiome;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = emissionRate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(boxSize.x - 1f, boxSize.y - 1f, 0.1f);

        // Unity ParticleSystem 규칙: x, y, z 속도 커브는 모두 동일한 모드(TwoConstants)여야 함
        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.3f, 0.8f);
        velocity.y = new ParticleSystem.MinMaxCurve(-0.5f, 0.2f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(color.a, 0.25f), new GradientAlphaKey(0f, 1f) }
        );
        colorOverLifetime.color = grad;

        ParticleSystemRenderer psRenderer = psObj.GetComponent<ParticleSystemRenderer>();
        psRenderer.material = defaultSpriteMaterial;
        psRenderer.sortingOrder = 14;
    }

    private static void EnsureResources()
    {
        if (softCircleSprite == null)
        {
            int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = (size - 1) * 0.5f;
            float maxDist = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    float t = Mathf.Clamp01(1f - (dist / maxDist));
                    float alpha = t * t * (3f - 2f * t);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            softCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        if (defaultSpriteMaterial == null)
        {
            Shader spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader != null)
            {
                defaultSpriteMaterial = new Material(spriteShader);
            }
        }
    }

#if UNITY_EDITOR
    [MenuItem("Hunting/Setup 2D Visual FX")]
    public static void SetupVisualFXFromMenu()
    {
        BiomeAtmosphereFX atmo = FindFirstObjectByType<BiomeAtmosphereFX>();
        HuntingJuiceFX juice = FindFirstObjectByType<HuntingJuiceFX>();

        if (atmo == null && juice == null)
        {
            GameObject fxManager = new GameObject("VisualFXManager");
            fxManager.transform.position = Vector3.zero;
            atmo = fxManager.AddComponent<BiomeAtmosphereFX>();
            juice = fxManager.AddComponent<HuntingJuiceFX>();
            Undo.RegisterCreatedObjectUndo(fxManager, "Setup 2D Visual FX");
            Selection.activeGameObject = fxManager;
        }
        else
        {
            GameObject target = atmo != null ? atmo.gameObject : juice.gameObject;
            if (atmo == null) target.AddComponent<BiomeAtmosphereFX>();
            if (juice == null) target.AddComponent<HuntingJuiceFX>();
            Selection.activeGameObject = target;
        }

        Debug.Log("[VisualFXManager] 구름 그림자, 바이옴 대기 입자, 발자국, 경계(!) 팝업, 총알 궤적 및 타격 파티클이 활성화되었습니다.");
    }
#endif
}
