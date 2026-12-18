using UnityEngine;
using UnityEngine.InputSystem;

public class Car : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 5f;

    public float MoveInputX { get; private set; }
    public float CurrentSpeed => MoveInputX * moveSpeed;

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null)
        {
            MoveInputX = 0f;
            return;
        }

        float input = 0f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) input -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) input += 1f;

        MoveInputX = input;
        transform.Translate(Vector2.right * (CurrentSpeed * Time.deltaTime));
    }
}
