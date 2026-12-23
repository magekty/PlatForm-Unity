using UnityEngine;

[CreateAssetMenu(fileName = "NewHerbivoreData", menuName = "Hunting/Herbivore Data", order = 1)]
public class HerbivoreData : ScriptableObject
{
    [Header("1. Basic Identity & Appearance")]
    public string speciesName = "Herbivore";
    public int maxHealth = 50;
    public float bodyScale = 1.0f;
    public Color bodyColor = Color.white;

    [Header("2. Core Movement & Detection")]
    public float wanderSpeed = 2.0f;
    public float fleeSpeed = 6.5f;
    public float detectionRadius = 5.0f;

    [Header("3. Ability 1: Retaliation & Charge (반격 및 돌진)")]
    public bool canRetaliate = false;
    public bool retaliateOnlyWhenHit = true;
    public float chargeSpeed = 9.0f;
    public float chargeDuration = 1.1f;
    public float chargeCooldown = 3.0f;
    public int contactDamage = 20;

    [Header("4. Ability 2: Aerial Flight (공중 비행)")]
    public bool isFlying = false;
    public bool ignoreObstacleCollisions = true;
    public Vector2 shadowOffset = new Vector2(0.18f, -0.28f);
    [Range(0.1f, 0.8f)]
    public float shadowAlpha = 0.35f;

    [Header("5. Ability 3: Aquatic Swimming (수영 가속)")]
    public bool canSwim = false;
    [Range(0.5f, 2.5f)]
    public float wetlandSpeedMultiplier = 1.6f;

    [Header("6. Ability 4: Desert Camouflage (사막 위장)")]
    public bool hasDesertCamouflage = false;
    [Range(0.05f, 0.6f)]
    public float camouflageAlpha = 0.18f;
    public float camouflageFadeSpeed = 5.0f;

    [Header("7. Ability 5: Ice Grip (빙판 미끄러짐 적응)")]
    public bool hasIceGrip = false;
    [Range(1.0f, 15.0f)]
    public float iceGripResponse = 8.0f;

    [Header("8. Habitat & Homing Instinct (선호 서식지 및 귀환 본능)")]
    public bool hasPreferredBiome = true;
    public BiomeManager.BiomeType preferredBiome = BiomeManager.BiomeType.Grassland;
    [Range(0.1f, 1.0f)]
    public float homingStrength = 0.65f;

    [Header("9. Flight Out-of-Bounds Return (비행 개체 벽 너머 도주 및 복귀)")]
    public float maxOutOfBoundsDistance = 6.0f;
    public float maxOutOfBoundsDuration = 2.8f;
}
