using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class BiomeManager : MonoBehaviour
{
    public enum BiomeType
    {
        Grassland, // 초원
        Desert,    // 사막
        Ice,       // 얼음
        Wetland    // 습지
    }

    [Header("Current Biome")]
    public BiomeType currentBiome = BiomeType.Grassland;

    [Header("Optional Ground Sprite (없으면 카메라 배경색만 변경)")]
    public SpriteRenderer groundRenderer;

    [Header("Biome Colors")]
    public Color grasslandColor = new Color(0.14f, 0.26f, 0.18f, 1f);
    public Color desertColor = new Color(0.76f, 0.64f, 0.42f, 1f);
    public Color iceColor = new Color(0.68f, 0.86f, 0.94f, 1f);
    public Color wetlandColor = new Color(0.16f, 0.32f, 0.38f, 1f);

    [Header("Ice Sliding Settings")]
    [Range(1f, 10f)]
    public float iceSlideResponse = 3.0f;

    private InputAction switchBiomeAction;
    private Camera mainCamera;

    private PlayerHuntingController player;
    private Rigidbody2D playerRb;
    private float basePlayerSpeed;
    private Vector2 smoothedPlayerVelocity;

    private readonly Dictionary<HerbivoreBase, float> baseWanderSpeeds = new Dictionary<HerbivoreBase, float>();
    private readonly Dictionary<HerbivoreBase, float> baseFleeSpeeds = new Dictionary<HerbivoreBase, float>();
    private readonly Dictionary<HerbivoreBase, Vector2> smoothedHerbivoreVelocities = new Dictionary<HerbivoreBase, Vector2>();

    private void Awake()
    {
        mainCamera = Camera.main;

        // F4 키 내장 바인딩
        switchBiomeAction = new InputAction("SwitchBiome", InputActionType.Button);
        switchBiomeAction.AddBinding("<Keyboard>/f4");
    }

    private void OnEnable()
    {
        switchBiomeAction?.Enable();
    }

    private void OnDisable()
    {
        switchBiomeAction?.Disable();
    }

    private void OnDestroy()
    {
        switchBiomeAction?.Dispose();
    }

    private void Start()
    {
        player = FindFirstObjectByType<PlayerHuntingController>();
        if (player != null)
        {
            playerRb = player.GetComponent<Rigidbody2D>();
            basePlayerSpeed = player.moveSpeed;
        }

        ApplyBiome(currentBiome);
    }

    private void Update()
    {
        if (switchBiomeAction.WasPressedThisFrame())
        {
            int nextIndex = ((int)currentBiome + 1) % 4;
            ApplyBiome((BiomeType)nextIndex);
        }

        UpdateBiomeVisualEffects();
    }

    private void FixedUpdate()
    {
        ApplyBiomePhysics();
    }

    public void ApplyBiome(BiomeType newBiome)
    {
        currentBiome = newBiome;

        Color targetColor = GetBiomeColor(newBiome);
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera != null)
        {
            mainCamera.backgroundColor = targetColor;
        }
        if (groundRenderer != null)
        {
            groundRenderer.color = targetColor;
        }

        float playerMultiplier = GetPlayerSpeedMultiplier(newBiome);
        if (player != null)
        {
            player.moveSpeed = basePlayerSpeed * playerMultiplier;
            if (playerRb != null) smoothedPlayerVelocity = playerRb.linearVelocity;
        }

        RefreshHerbivoreStats();
    }

    private void RefreshHerbivoreStats()
    {
        float animalMultiplier = GetAnimalSpeedMultiplier(currentBiome);
        HerbivoreBase[] animals = FindObjectsByType<HerbivoreBase>(FindObjectsSortMode.None);

        foreach (HerbivoreBase animal in animals)
        {
            if (animal == null) continue;

            if (!baseWanderSpeeds.ContainsKey(animal))
            {
                baseWanderSpeeds[animal] = animal.wanderSpeed;
                baseFleeSpeeds[animal] = animal.fleeSpeed;
            }

            animal.wanderSpeed = baseWanderSpeeds[animal] * animalMultiplier;
            animal.fleeSpeed = baseFleeSpeeds[animal] * animalMultiplier;
        }
    }

    private void UpdateBiomeVisualEffects()
    {
        HerbivoreBase[] animals = FindObjectsByType<HerbivoreBase>(FindObjectsSortMode.None);

        foreach (HerbivoreBase animal in animals)
        {
            if (animal == null) continue;

            // 스포너로 늦게 생성된 동물도 기본 스탯 등록
            if (!baseWanderSpeeds.ContainsKey(animal))
            {
                baseWanderSpeeds[animal] = animal.wanderSpeed;
                baseFleeSpeeds[animal] = animal.fleeSpeed;
                float mult = GetAnimalSpeedMultiplier(currentBiome);
                animal.wanderSpeed *= mult;
                animal.fleeSpeed *= mult;
            }

            SpriteRenderer sr = animal.GetComponent<SpriteRenderer>();
            Rigidbody2D rb = animal.GetComponent<Rigidbody2D>();
            if (sr == null || rb == null) continue;

            // 사막 바이옴일 때 멈춰 있으면 모래 위장(반투명), 움직이면 원래 색상 복구
            float targetAlpha = 1f;
            if (currentBiome == BiomeType.Desert && rb.linearVelocity.sqrMagnitude < 0.05f)
            {
                targetAlpha = 0.25f;
            }

            Color c = animal.bodyColor;
            c.a = Mathf.Lerp(sr.color.a, targetAlpha, Time.deltaTime * 6f);
            sr.color = c;
        }
    }

    private void ApplyBiomePhysics()
    {
        if (currentBiome != BiomeType.Ice) return;

        // 얼음 바이옴: 기존 스크립트가 설정한 목표 속도에 관성 보간을 덮어씌워 미끄러짐 구현
        if (playerRb != null)
        {
            smoothedPlayerVelocity = Vector2.Lerp(smoothedPlayerVelocity, playerRb.linearVelocity, Time.fixedDeltaTime * iceSlideResponse);
            playerRb.linearVelocity = smoothedPlayerVelocity;
        }

        HerbivoreBase[] animals = FindObjectsByType<HerbivoreBase>(FindObjectsSortMode.None);
        foreach (HerbivoreBase animal in animals)
        {
            if (animal == null) continue;
            Rigidbody2D rb = animal.GetComponent<Rigidbody2D>();
            if (rb == null) continue;

            if (!smoothedHerbivoreVelocities.ContainsKey(animal))
            {
                smoothedHerbivoreVelocities[animal] = rb.linearVelocity;
            }

            Vector2 nextVel = Vector2.Lerp(smoothedHerbivoreVelocities[animal], rb.linearVelocity, Time.fixedDeltaTime * iceSlideResponse);
            smoothedHerbivoreVelocities[animal] = nextVel;
            rb.linearVelocity = nextVel;
        }
    }

    private Color GetBiomeColor(BiomeType biome)
    {
        switch (biome)
        {
            case BiomeType.Desert: return desertColor;
            case BiomeType.Ice: return iceColor;
            case BiomeType.Wetland: return wetlandColor;
            default: return grasslandColor;
        }
    }

    private float GetPlayerSpeedMultiplier(BiomeType biome)
    {
        switch (biome)
        {
            case BiomeType.Desert: return 0.85f;
            case BiomeType.Ice: return 1.15f;
            case BiomeType.Wetland: return 0.70f;
            default: return 1.0f;
        }
    }

    private float GetAnimalSpeedMultiplier(BiomeType biome)
    {
        switch (biome)
        {
            case BiomeType.Desert: return 1.0f;
            case BiomeType.Ice: return 1.1f;
            case BiomeType.Wetland: return 0.75f;
            default: return 1.0f;
        }
    }

    private void OnGUI()
    {
        GUIStyle style = new GUIStyle(GUI.skin.box);
        style.fontSize = 16;
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = Color.white;
        style.alignment = TextAnchor.MiddleLeft;

        string biomeLabel = currentBiome switch
        {
            BiomeType.Grassland => "초원 (Grassland) - 기본 환경",
            BiomeType.Desert => "사막 (Desert) - 이동 둔화 / 동물 정지 위장",
            BiomeType.Ice => "얼음 (Ice) - 빙판 관성 미끄러짐",
            BiomeType.Wetland => "습지 (Wetland) - 물가 이동 속도 감소",
            _ => currentBiome.ToString()
        };

        GUI.Box(new Rect(15, 15, 360, 36), $" [F4] 바이옴: {biomeLabel}", style);
    }
}
