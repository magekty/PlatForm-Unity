using UnityEngine;

[CreateAssetMenu(fileName = "NewHerbivoreData", menuName = "Hunting/Herbivore Data", order = 1)]
public class HerbivoreData : ScriptableObject
{
    [Header("1. 기본 외형 및 스탯 (Base Stats)")]
    public string speciesName = "New Herbivore";
    public int maxHealth = 50;
    public float wanderSpeed = 2.0f;
    public float fleeSpeed = 5.5f;
    public float detectionRadius = 5.0f;
    public float bodyScale = 1.0f;
    public Color bodyColor = Color.white;

    [Header("2. [능력 1] 반격 및 돌진 (Retaliation)")]
    public bool canRetaliate = false;
    [Tooltip("체크 시 총에 맞았을 때만 반격하고, 해제 시 감지 거리 내 접근만 해도 돌진합니다.")]
    public bool retaliateOnlyWhenHit = true;
    public float chargeSpeed = 8.5f;
    public int contactDamage = 15;
    public float chargeDuration = 1.4f;
    public float chargeCooldown = 2.0f;

    [Header("3. [능력 2] 공중 비행 (Flying)")]
    public bool isFlying = false;
    [Tooltip("비행 중 일반 벽/장애물 콜라이더를 무시하고 통과합니다.")]
    public bool ignoreObstacleCollisions = true;
    public Vector2 shadowOffset = new Vector2(0.15f, -0.45f);
    [Range(0f, 1f)]
    public float shadowAlpha = 0.35f;

    [Header("4. [능력 3] 수영 및 습지 적응 (Swimming)")]
    public bool canSwim = false;
    [Tooltip("습지(Wetland) 바이옴 또는 물 구역 진입 시 이동 속도 배율")]
    public float wetlandSpeedMultiplier = 1.45f;

    [Header("5. [능력 4] 사막 모래 위장 (Desert Camouflage)")]
    public bool hasDesertCamouflage = false;
    [Range(0.05f, 1f)]
    public float camouflageAlpha = 0.18f;
    public float camouflageFadeSpeed = 6.0f;

    [Header("6. [능력 5] 빙판 마찰 적응 (Ice Grip)")]
    public bool hasIceGrip = false;
    [Tooltip("얼음 바이옴에서 방향 전환 반응성 (높을수록 미끄러지지 않음)")]
    public float iceGripResponse = 12.0f;
}
