using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class BiomeZone : MonoBehaviour
{
    [Header("Zone Biome Setting")]
    public BiomeManager.BiomeType zoneBiome = BiomeManager.BiomeType.Grassland;

    private void Awake()
    {
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        box.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        EntityBiomeState state = GetOrAddBiomeState(other.gameObject);
        if (state != null)
        {
            state.EnterZone(this);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        EntityBiomeState state = other.GetComponent<EntityBiomeState>();
        if (state != null)
        {
            state.ExitZone(this);
        }
    }

    private EntityBiomeState GetOrAddBiomeState(GameObject target)
    {
        if (target.GetComponent<PlayerHuntingController>() == null &&
            target.GetComponent<HerbivoreExpanded>() == null)
        {
            return null;
        }

        EntityBiomeState state = target.GetComponent<EntityBiomeState>();
        if (state == null)
        {
            state = target.AddComponent<EntityBiomeState>();
        }
        return state;
    }
}

public class EntityBiomeState : MonoBehaviour
{
    private readonly List<BiomeZone> activeZones = new List<BiomeZone>();
    private PlayerHuntingController playerController;
    private Rigidbody2D rb;
    private float basePlayerSpeed;
    private bool hasBaseSpeed;
    private Vector2 smoothedPlayerVelocity;

    public bool HasActiveZone => activeZones.Count > 0;
    public BiomeManager.BiomeType CurrentZoneBiome =>
        activeZones.Count > 0 ? activeZones[activeZones.Count - 1].zoneBiome : BiomeManager.BiomeType.Grassland;

    private void Awake()
    {
        playerController = GetComponent<PlayerHuntingController>();
        rb = GetComponent<Rigidbody2D>();
        if (playerController != null)
        {
            basePlayerSpeed = playerController.moveSpeed;
            hasBaseSpeed = true;
        }
    }

    public void EnterZone(BiomeZone zone)
    {
        if (zone == null) return;
        activeZones.Remove(zone);
        activeZones.Add(zone);
        ApplyPlayerZoneModifiers();
    }

    public void ExitZone(BiomeZone zone)
    {
        if (zone == null) return;
        activeZones.Remove(zone);
        ApplyPlayerZoneModifiers();
    }

    private void ApplyPlayerZoneModifiers()
    {
        if (playerController == null || !hasBaseSpeed) return;

        if (!HasActiveZone)
        {
            playerController.moveSpeed = basePlayerSpeed;
            return;
        }

        float mult = CurrentZoneBiome switch
        {
            BiomeManager.BiomeType.Desert => 0.85f,
            BiomeManager.BiomeType.Ice => 1.15f,
            BiomeManager.BiomeType.Wetland => 0.70f,
            _ => 1.0f
        };

        playerController.moveSpeed = basePlayerSpeed * mult;
        if (rb != null)
        {
            smoothedPlayerVelocity = rb.linearVelocity;
        }
    }

    private void FixedUpdate()
    {
        if (playerController == null || rb == null || !HasActiveZone) return;

        if (CurrentZoneBiome == BiomeManager.BiomeType.Ice)
        {
            smoothedPlayerVelocity = Vector2.Lerp(smoothedPlayerVelocity, rb.linearVelocity, Time.fixedDeltaTime * 3.0f);
            rb.linearVelocity = smoothedPlayerVelocity;
        }
        else
        {
            smoothedPlayerVelocity = rb.linearVelocity;
        }
    }
}
