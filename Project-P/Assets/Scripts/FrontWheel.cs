using UnityEngine;

public class FrontWheel : MonoBehaviour
{
    [SerializeField] private float wheelRadius = 0.5f;

    private Car car;

    private void Awake()
    {
        car = GetComponentInParent<Car>();
    }

    private void Update()
    {
        if (car == null || wheelRadius <= 0f) return;

        float rotationDeg = -(car.CurrentSpeed / wheelRadius) * Mathf.Rad2Deg * Time.deltaTime;
        transform.Rotate(0f, 0f, rotationDeg);
    }
}
