using UnityEngine;

public class Bottom : MonoBehaviour
{
    [SerializeField] private float idleVibration = 0.008f;
    [SerializeField] private float driveVibration = 0.02f;
    [SerializeField] private float vibrationSpeed = 28f;

    private Car car;
    private Vector3 initialLocalPos;

    private void Awake()
    {
        car = GetComponentInParent<Car>();
        initialLocalPos = transform.localPosition;
    }

    private void Update()
    {
        bool isMoving = car != null && Mathf.Abs(car.CurrentSpeed) > 0.01f;
        float amp = isMoving ? driveVibration : idleVibration;
        float offsetY = Mathf.Sin(Time.time * vibrationSpeed) * amp;

        transform.localPosition = initialLocalPos + new Vector3(0f, offsetY, 0f);
    }
}
