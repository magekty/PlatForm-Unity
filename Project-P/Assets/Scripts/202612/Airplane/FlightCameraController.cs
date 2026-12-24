using UnityEngine;

[RequireComponent(typeof(Camera))]
public class FlightCameraController : MonoBehaviour
{
    [Header("References")]
    public PlaneController targetPlane;
    public FlightDataSO flightData;

    private Camera _cam;
    private Vector3 _currentVelocity;

    private void Awake()
    {
        _cam = GetComponent<Camera>();
        _cam.orthographic = true;
    }

    private void Start()
    {
        if (targetPlane == null)
        {
            targetPlane = FindFirstObjectByType<PlaneController>();
        }

        if (flightData == null && targetPlane != null)
        {
            flightData = targetPlane.flightData;
        }

        if (flightData == null)
        {
            flightData = ScriptableObject.CreateInstance<FlightDataSO>();
        }

        _cam.orthographicSize = flightData.baseCameraOrthoSize;
        _currentVelocity = Vector3.zero;

        if (targetPlane != null)
        {
            transform.position = new Vector3(
                targetPlane.transform.position.x + flightData.baseLookAheadX,
                Mathf.Max(flightData.minCameraY, targetPlane.transform.position.y + flightData.verticalOffset),
                -10f
            );
        }
    }

    private void LateUpdate()
    {
        if (targetPlane == null || flightData == null) return;

        float dt = Time.deltaTime;
        float speedRatio = targetPlane.SpeedRatio;
        float forwardAccel = Mathf.Max(0f, targetPlane.CurrentAcceleration);

        // 1. 속도 및 가속도 비례 동적 줌
        float speedZoom = Mathf.Lerp(
            flightData.baseCameraOrthoSize,
            flightData.maxCameraOrthoSize,
            speedRatio
        );
        float accelBonus = Mathf.Clamp(forwardAccel * flightData.accelerationZoomFactor, 0f, 2.5f);
        float targetOrthoSize = Mathf.Min(flightData.maxCameraOrthoSize + 2.5f, speedZoom + accelBonus);

        _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, targetOrthoSize, flightData.zoomSmoothSpeed * dt);

        // 2. SmoothDamp 기반 무진동 전방 시야 추적
        float lookAheadX = Mathf.Lerp(flightData.baseLookAheadX, flightData.maxSpeedLookAheadX, speedRatio);
        Vector3 desiredPos = new Vector3(
            targetPlane.transform.position.x + lookAheadX,
            Mathf.Max(flightData.minCameraY, targetPlane.transform.position.y + flightData.verticalOffset),
            -10f
        );

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPos,
            ref _currentVelocity,
            Mathf.Max(0.01f, flightData.followSmoothTime)
        );
    }
}
