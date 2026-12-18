using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class Window : MonoBehaviour
{
    [SerializeField] private Color shineColor = Color.white;
    [SerializeField] [Range(0f, 0.5f)] private float shineIntensity = 0.2f;
    [SerializeField] private float pulseSpeed = 2f;

    private SpriteRenderer spriteRenderer;
    private Color baseColor;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        baseColor = spriteRenderer.color;
    }

    private void Update()
    {
        float t = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f;
        spriteRenderer.color = Color.Lerp(baseColor, shineColor, t * shineIntensity);
    }
}
