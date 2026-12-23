using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class MigratoryBirdFlock : MonoBehaviour
{
    [Header("Flock Composition")]
    public int birdCount = 14;
    public float birdScale = 0.52f;
    public Color birdColor = new Color(0.96f, 0.98f, 1.0f, 0.95f);
    public Color shadowColor = new Color(0.05f, 0.08f, 0.14f, 0.24f);
    public Vector2 shadowOffset = new Vector2(0.45f, -0.65f);

    [Header("Flight & Curve Movement")]
    public float cruiseSpeed = 6.8f;
    public float maxSpeed = 8.8f;
    public float turnResponsiveness = 4.2f;
    [Tooltip("외곽 벽 바깥으로 나가는 여유 거리 (작을수록 금방 맵 안으로 복귀)")]
    public float extendBeyondWall = 3.5f;
    [Tooltip("시간이 지남에 따라 비행 8자 궤도가 천천히 회전하는 속도")]
    public float orbitPrecessionSpeed = 0.06f;

    [Header("Boids Flocking Weights")]
    public float neighborRadius = 3.2f;
    public float separationDistance = 1.15f;
    public float separationWeight = 2.4f;
    public float alignmentWeight = 1.3f;
    public float cohesionWeight = 1.2f;
    public float routeGuideWeight = 2.6f;

    [Header("Wing Flap Animation")]
    public float wingFlapSpeed = 9.0f;
    [Range(0.05f, 0.45f)]
    public float wingFlapAmount = 0.22f;

    private readonly List<BirdAgent> birds = new List<BirdAgent>();
    private float mapHalfWidth = 24f;
    private float mapHalfHeight = 14f;
    private float curvePhase;
    private Vector2 guidePosition;

    private static Sprite birdTriangleSprite;

    private class BirdAgent
    {
        public Transform root;
        public Transform bodyVisual;
        public Transform shadowVisual;
        public Vector2 position;
        public Vector2 velocity;
        public float flapPhase;
        public float speedMultiplier;
    }

    private void Start()
    {
        SyncMapDimensions();
        EnsureBirdSprite();

        // 시작 즉시 화면 안쪽에서 비행하도록 phase = 0 (맵 중앙 부근)에서 출발
        curvePhase = 0f;
        guidePosition = EvaluateFigureEightRoute(curvePhase);

        SpawnFlock();
    }

    private void SyncMapDimensions()
    {
        FourBiomeMapGenerator mapGen = FindFirstObjectByType<FourBiomeMapGenerator>();
        if (mapGen != null)
        {
            mapHalfWidth = mapGen.mapWidth * 0.5f;
            mapHalfHeight = mapGen.mapHeight * 0.5f;
        }
    }

    private void SpawnFlock()
    {
        Vector2 initialDir = (EvaluateFigureEightRoute(curvePhase + 0.08f) - guidePosition).normalized;
        if (initialDir.sqrMagnitude < 0.001f) initialDir = Vector2.right;

        for (int i = 0; i < birdCount; i++)
        {
            GameObject birdObj = new GameObject($"MigratoryBird_{i + 1}");
            birdObj.transform.SetParent(transform, false);

            Vector2 scatter = Random.insideUnitCircle * 2.0f;
            Vector2 spawnPos = guidePosition + scatter;
            birdObj.transform.position = new Vector3(spawnPos.x, spawnPos.y, 0f);

            GameObject bodyObj = new GameObject("Body");
            bodyObj.transform.SetParent(birdObj.transform, false);
            bodyObj.transform.localScale = new Vector3(birdScale, birdScale * 1.25f, 1f);

            SpriteRenderer bodySr = bodyObj.AddComponent<SpriteRenderer>();
            bodySr.sprite = birdTriangleSprite;
            bodySr.color = birdColor;
            bodySr.sortingOrder = 22;

            GameObject shadowObj = new GameObject("Shadow");
            shadowObj.transform.SetParent(birdObj.transform, false);
            shadowObj.transform.localPosition = shadowOffset;
            shadowObj.transform.localScale = new Vector3(birdScale * 0.85f, birdScale * 1.05f, 1f);

            SpriteRenderer shadowSr = shadowObj.AddComponent<SpriteRenderer>();
            shadowSr.sprite = birdTriangleSprite;
            shadowSr.color = shadowColor;
            shadowSr.sortingOrder = 16;

            birds.Add(new BirdAgent
            {
                root = birdObj.transform,
                bodyVisual = bodyObj.transform,
                shadowVisual = shadowObj.transform,
                position = spawnPos,
                velocity = initialDir * cruiseSpeed,
                flapPhase = Random.Range(0f, Mathf.PI * 2f),
                speedMultiplier = Random.Range(0.95f, 1.05f)
            });
        }
    }

    private void Update()
    {
        if (birds.Count == 0) return;

        float dt = Time.deltaTime;
        AdvanceRouteAtConstantSpeed(dt);
        UpdateFlockBoids(dt);
    }

    // 등속 보정: 8자 곡선의 어느 구간에서도 가이드가 일정 속도로 맵 내부와 외곽을 가로지르도록 진행
    private void AdvanceRouteAtConstantSpeed(float dt)
    {
        const float delta = 0.01f;
        Vector2 p0 = EvaluateFigureEightRoute(curvePhase);
        Vector2 p1 = EvaluateFigureEightRoute(curvePhase + delta);
        float arcPerUnitPhase = Vector2.Distance(p0, p1) / delta;

        if (arcPerUnitPhase > 0.001f)
        {
            curvePhase += (cruiseSpeed * dt) / arcPerUnitPhase;
        }
        else
        {
            curvePhase += dt * 0.3f;
        }

        guidePosition = EvaluateFigureEightRoute(curvePhase);
    }

    // 맵 중앙과 4개 바이옴을 대각선으로 가로지르며 좌우 벽 바깥(extendBeyondWall)만 살짝 돌고 복귀하는 8자 곡선
    private Vector2 EvaluateFigureEightRoute(float t)
    {
        float reachX = mapHalfWidth + extendBeyondWall;
        float reachY = mapHalfHeight * 0.82f;

        float rawX = Mathf.Sin(t) * reachX;
        float rawY = Mathf.Sin(t * 2f) * reachY;

        // 시간이 지남에 따라 비행 각도가 조금씩 틀어져 매번 새로운 코스로 횡단
        float tilt = Mathf.Sin(Time.time * orbitPrecessionSpeed) * 0.28f;
        float cos = Mathf.Cos(tilt);
        float sin = Mathf.Sin(tilt);

        float x = rawX * cos - rawY * sin;
        float y = rawX * sin + rawY * cos;

        // 세로 방향으로는 외곽 벽 밖으로 과도하게 빠지지 않도록 클램프
        float maxY = mapHalfHeight + extendBeyondWall * 0.6f;
        y = Mathf.Clamp(y, -maxY, maxY);

        return new Vector2(x, y);
    }

    private void UpdateFlockBoids(float dt)
    {
        int count = birds.Count;

        for (int i = 0; i < count; i++)
        {
            BirdAgent self = birds[i];
            if (self.root == null) continue;

            Vector2 separation = Vector2.zero;
            Vector2 alignment = Vector2.zero;
            Vector2 cohesion = Vector2.zero;
            int neighborCount = 0;
            int closeCount = 0;

            for (int j = 0; j < count; j++)
            {
                if (i == j) continue;
                BirdAgent other = birds[j];

                Vector2 diff = self.position - other.position;
                float dist = diff.magnitude;

                if (dist < neighborRadius && dist > 0.0001f)
                {
                    alignment += other.velocity;
                    cohesion += other.position;
                    neighborCount++;

                    if (dist < separationDistance)
                    {
                        separation += diff.normalized / dist;
                        closeCount++;
                    }
                }
            }

            Vector2 steer = Vector2.zero;

            if (closeCount > 0)
            {
                separation /= closeCount;
                steer += separation.normalized * separationWeight;
            }

            if (neighborCount > 0)
            {
                alignment /= neighborCount;
                steer += alignment.normalized * alignmentWeight;

                cohesion = (cohesion / neighborCount) - self.position;
                if (cohesion.sqrMagnitude > 0.001f)
                {
                    steer += cohesion.normalized * cohesionWeight;
                }
            }

            Vector2 toGuide = guidePosition - self.position;
            float distToGuide = toGuide.magnitude;
            if (distToGuide > 0.001f)
            {
                // 가이드와 거리가 벌어지면 추종력을 높여 대열 이탈 방지
                float dynamicGuideWeight = routeGuideWeight * Mathf.Clamp(distToGuide * 0.45f, 0.8f, 2.5f);
                steer += toGuide.normalized * dynamicGuideWeight;
            }

            Vector2 desiredVelocity = (self.velocity.normalized + steer * dt * turnResponsiveness).normalized * (cruiseSpeed * self.speedMultiplier);
            desiredVelocity = Vector2.ClampMagnitude(desiredVelocity, maxSpeed);

            self.velocity = Vector2.Lerp(self.velocity, desiredVelocity, dt * turnResponsiveness);
            self.position += self.velocity * dt;
            self.root.position = new Vector3(self.position.x, self.position.y, 0f);

            if (self.velocity.sqrMagnitude > 0.01f)
            {
                float angle = Mathf.Atan2(self.velocity.y, self.velocity.x) * Mathf.Rad2Deg - 90f;
                Quaternion targetRot = Quaternion.Euler(0f, 0f, angle);
                self.root.rotation = Quaternion.Slerp(self.root.rotation, targetRot, dt * 8f);

                if (self.shadowVisual != null)
                {
                    self.shadowVisual.position = self.root.position + (Vector3)shadowOffset;
                    self.shadowVisual.rotation = targetRot;
                }
            }

            if (self.bodyVisual != null)
            {
                float flap = 1f - Mathf.Abs(Mathf.Sin(Time.time * wingFlapSpeed + self.flapPhase)) * wingFlapAmount;
                self.bodyVisual.localScale = new Vector3(birdScale * flap, birdScale * 1.25f, 1f);
            }
        }
    }

    private static void EnsureBirdSprite()
    {
        if (birdTriangleSprite != null) return;

        int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float centerX = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
        {
            float ny = (float)y / (size - 1);
            float halfWidth = (1f - ny) * (size * 0.46f);
            float tailNotchY = 0.16f;

            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x - centerX);
                float normalizedX = halfWidth > 0.01f ? dx / halfWidth : 1f;
                float minY = (1f - normalizedX) * tailNotchY;

                bool inside = dx <= halfWidth && ny >= minY;
                tex.SetPixel(x, y, inside ? Color.white : Color.clear);
            }
        }
        tex.Apply();

        birdTriangleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        birdTriangleSprite.name = "ProceduralBirdTriangle";
    }

#if UNITY_EDITOR
    [MenuItem("Hunting/Spawn Migratory Bird Flock")]
    public static void SpawnFlockFromMenu()
    {
        MigratoryBirdFlock existing = FindFirstObjectByType<MigratoryBirdFlock>();
        if (existing == null)
        {
            GameObject flockObj = new GameObject("MigratoryBirdFlock");
            flockObj.transform.position = Vector3.zero;
            existing = flockObj.AddComponent<MigratoryBirdFlock>();
            Undo.RegisterCreatedObjectUndo(flockObj, "Spawn Migratory Bird Flock");
        }

        Selection.activeGameObject = existing.gameObject;
        Debug.Log("[MigratoryBirdFlock] 군집 AI 철새 떼가 씬에 배치되었습니다. Play 시 벽 너머와 맵 상공을 곡선으로 비행합니다.");
    }
#endif
}
