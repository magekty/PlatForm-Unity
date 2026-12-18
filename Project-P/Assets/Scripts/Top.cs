using UnityEngine;

public class Top : MonoBehaviour
{
    [SerializeField] private float bounceHeight = 0.04f;
    [SerializeField] private float bounceFrequency = 10f;
    [SerializeField] private float tiltAngle = 2.5f;
    [SerializeField] private float smoothSpeed = 8f;

    private Car car;
    private Vector3 initialLocalPos;
    private float initialLocalZ;

    private void Awake()
    {
        car = GetComponentInParent<Car>();
        initialLocalPos = transform.localPosition;
        initialLocalZ = transform.localEulerAngles.z;
    }

    private void Update()
    {
        float speedAbs = car != null ? Mathf.Abs(car.CurrentSpeed) : 0f;
        float inputX = car != null ? car.MoveInputX : 0f;

        float offsetY = speedAbs > 0.01f
            ? Mathf.Sin(Time.time * bounceFrequency) * bounceHeight
            : Mathf.Sin(Time.time * 4f) * (bounceHeight * 0.25f);

        transform.localPosition = initialLocalPos + new Vector3(0f, offsetY, 0f);

        float targetZ = initialLocalZ - inputX * tiltAngle;
        float currentZ = Mathf.LerpAngle(transform.localEulerAngles.z, targetZ, Time.deltaTime * smoothSpeed);
        transform.localRotation = Quaternion.Euler(0f, 0f, currentZ);
    }
}
