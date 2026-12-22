using System;
using UnityEngine;

public class LevelDesignManager : MonoBehaviour
{
    public static LevelDesignManager Instance { get; private set; }

    [Header("Movement & Rotation")]
    public float maxSpeed = 18f;
    public float acceleration = 24f;
    public float deceleration = 16f;
    public float jumpForce = 13.5f;
    public float rotationSpeedRetention = 0.75f;
    public float rotationCooldown = 0.15f;

    [Header("Damage & Combat")]
    public int maxLives = 3;
    public float wallDamageSpeedRatio = 0.5f;
    public float fallDamageSpeedThreshold = 20f;
    public float stompAngleThreshold = 60f;
    public float sideHitSpeedMultiplier = 0.4f;
    public float invulnerabilityDuration = 0.8f;

    [Header("Score & Combo")]
    public float comboWindowSeconds = 4.0f;
    public int baseTimeScore = 10000;
    public int timePenaltyPerSecond = 25;
    public int stompBasePoints = 200;
    public int lifeBonusPoints = 1000;

    [Header("Level Generation")]
    public int segmentCount = 38;
    public int randomSeed = 12345;
    public float chunkLength = 28f;

    [Header("Camera & Juice Settings")]
    public float baseOrthoSize = 11f;
    public float maxSpeedOrthoSize = 15f;
    public float lookAheadDistance = 6f;
    public float rotationTiltAngle = 2.5f;
    public bool enableScreenShake = true;
    public float cameraZoomMultiplier = 1.0f;

    [Header("Debug F4 Options")]
    public bool debugModeActive = false;
    public bool showVelocityStats = true;
    public bool showCollisionRays = true;
    public bool showStompCone = true;

    public event Action<int> OnRotate90;
    public event Action OnWallCrash;
    public event Action OnFallDamage;
    public event Action<int> OnEnemyStomp;
    public event Action OnSideHitPenalty;
    public event Action<bool> OnEnterDangerSpeed;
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

    public void TriggerRotate90(int direction)
    {
        OnRotate90?.Invoke(direction);
    }

    public void TriggerWallCrash()
    {
        OnWallCrash?.Invoke();
    }

    public void TriggerFallDamage()
    {
        OnFallDamage?.Invoke();
    }

    public void TriggerEnemyStomp(int currentCombo)
    {
        OnEnemyStomp?.Invoke(currentCombo);
    }

    public void TriggerSideHitPenalty()
    {
        OnSideHitPenalty?.Invoke();
    }

    public void TriggerEnterDangerSpeed(bool isDanger)
    {
        OnEnterDangerSpeed?.Invoke(isDanger);
    }

    public void TriggerGoalReached()
    {
        OnGoalReached?.Invoke();
    }
}
