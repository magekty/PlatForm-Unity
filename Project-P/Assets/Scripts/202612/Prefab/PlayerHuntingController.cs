using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class PlayerHuntingController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 6.5f;

    [Header("Combat & Weapon Settings")]
    public GameObject bulletPrefab;
    public Transform firePoint;
    public float bulletSpeed = 16f;
    public float fireCooldown = 0.2f;

    private Rigidbody2D rb;
    private Camera mainCamera;

    private InputAction moveAction;
    private InputAction aimAction;
    private InputAction fireAction;

    private Vector2 moveInput;
    private Vector2 aimScreenPosition;
    private float nextFireTime;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        mainCamera = Camera.main;

        SetupEmbeddedInputActions();
    }

    private void SetupEmbeddedInputActions()
    {
        moveAction = new InputAction("Move", InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");

        aimAction = new InputAction("Aim", InputActionType.Value);
        aimAction.AddBinding("<Mouse>/position");

        fireAction = new InputAction("Fire", InputActionType.Button);
        fireAction.AddBinding("<Mouse>/leftButton");
    }

    private void OnEnable()
    {
        moveAction?.Enable();
        aimAction?.Enable();
        fireAction?.Enable();
    }

    private void OnDisable()
    {
        moveAction?.Disable();
        aimAction?.Disable();
        fireAction?.Disable();
    }

    private void OnDestroy()
    {
        moveAction?.Dispose();
        aimAction?.Dispose();
        fireAction?.Dispose();
    }

    private void Update()
    {
        moveInput = moveAction.ReadValue<Vector2>();
        if (moveInput.sqrMagnitude > 1f)
        {
            moveInput.Normalize();
        }

        aimScreenPosition = aimAction.ReadValue<Vector2>();
        RotateTowardMouse();

        if (fireAction.IsPressed() && Time.time >= nextFireTime)
        {
            FireBullet();
            nextFireTime = Time.time + fireCooldown;
        }
    }

    private void FixedUpdate()
    {
        rb.linearVelocity = moveInput * moveSpeed;
    }

    private void RotateTowardMouse()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
            if (mainCamera == null) return;
        }

        Vector3 screenPos = new Vector3(aimScreenPosition.x, aimScreenPosition.y, Mathf.Abs(mainCamera.transform.position.z));
        Vector3 worldPos = mainCamera.ScreenToWorldPoint(screenPos);
        Vector2 lookDir = (Vector2)(worldPos - transform.position);

        if (lookDir.sqrMagnitude > 0.0001f)
        {
            transform.up = lookDir.normalized;
        }
    }

    private void FireBullet()
    {
        if (bulletPrefab == null) return;

        Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position + transform.up * 0.6f;
        Quaternion spawnRot = transform.rotation;

        GameObject bulletObj = Instantiate(bulletPrefab, spawnPos, spawnRot);
        HuntingBullet bullet = bulletObj.GetComponent<HuntingBullet>();
        if (bullet != null)
        {
            bullet.Initialize(transform.up, bulletSpeed);
        }
        else if (bulletObj.TryGetComponent<Rigidbody2D>(out var bulletRb))
        {
            bulletRb.linearVelocity = (Vector2)transform.up * bulletSpeed;
        }
    }
}
