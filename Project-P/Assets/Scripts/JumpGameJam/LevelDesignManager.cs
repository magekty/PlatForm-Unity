using System;
using UnityEngine;

public class LevelDesignManager : MonoBehaviour
{
    public static LevelDesignManager Instance { get; private set; }

    [Header("Movement & Acceleration")]
    public float maxSpeed = 18f;
    public float acceleration = 24f;
    public float deceleration = 16f;
    public float jumpForce = 13.5f;

    [Header("Stomp Overdrive Boost")]
    public float stompOverdriveMaxSpeed = 24f;
    public float stompSpeedBoost = 3.5f;
    public float stompOverdriveDuration = 3.5f;
    public float stompAccelerationMultiplier = 1.35f;

    [Header("90-Degree Rotation")]
    [Range(0.1f, 1f)] public float rotationSpeedRetention = 0.78f;
    public float rotationCooldown = 0.15f;

    [Header("Damage & Combat Rules")]
    [Range(0.1f, 1f)] public float wallDamageSpeedRatio = 0.5f;
    public float fallDamageSpeedThreshold = 20f;
    public float stompAngleThreshold = 60f;
    [Range(0.1f, 1f)] public float sideHitSpeedMultiplier = 0.4f;
    public float invulnerabilityDuration = 0.8f;
    public float comboWindowSeconds = 4.0f;

    [Header("Lives & Scoring")]
    public int maxLives = 3;
    public int stompBasePoints = 200;
    public int baseTimeScore = 20000;
    public int timePenaltyPerSecond = 25;
    public int lifeBonusPoints = 1000;

    [Header("Camera & Juice")]
    public float baseOrthoSize = 11f;
    public float maxSpeedOrthoSize = 15f;
    [Range(0.7f, 1.4f)] public float cameraZoomMultiplier = 1.0f;
    public float lookAheadDistance = 6f;
    public bool enableScreenShake = true;

    [Header("Procedural Level Generation (Double Length Target)")]
    public int segmentCount = 100;
    public int randomSeed = 12345;
    public float chunkLength = 36f;

    [Header("Debug Overlay (F4)")]
    public bool debugModeActive = false;
    public bool showVelocityStats = true;
    public bool showCollisionRays = true;
    public bool showStompCone = true;

    public event Action<int> OnRotate90;
    public event Action<bool> OnEnterDangerSpeed;
    public event Action OnWallCrash;
    public event Action OnFallDamage;
    public event Action<int> OnEnemyStomp;
    public event Action OnSideHitPenalty;
    public event Action OnGoalReached;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public void TriggerRotate90(int direction) => OnRotate90?.Invoke(direction);
    public void TriggerEnterDangerSpeed(bool isDanger) => OnEnterDangerSpeed?.Invoke(isDanger);
    public void TriggerWallCrash() => OnWallCrash?.Invoke();
    public void TriggerFallDamage() => OnFallDamage?.Invoke();
    public void TriggerEnemyStomp(int combo) => OnEnemyStomp?.Invoke(combo);
    public void TriggerSideHitPenalty() => OnSideHitPenalty?.Invoke();
    public void TriggerGoalReached() => OnGoalReached?.Invoke();
}
