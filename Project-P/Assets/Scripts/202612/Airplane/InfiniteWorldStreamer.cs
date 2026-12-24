using System.Collections.Generic;
using UnityEngine;

public class InfiniteWorldStreamer : MonoBehaviour
{
    [Header("References")]
    public PlaneController targetPlane;
    public FlightDataSO flightData;

    [Header("Generated Sprites")]
    public Sprite squareSprite;
    public Sprite circleSprite;

    private readonly Dictionary<int, GameObject> _activeGroundChunks = new Dictionary<int, GameObject>();
    private readonly List<Transform> _cloudPool = new List<Transform>();
    private readonly List<Transform> _highAltitudeBands = new List<Transform>();

    private PhysicsMaterial2D _zeroBounceMaterial;
    private float _groundTopY;
    private float _startX;
    private int _lastCenterChunkIndex = int.MinValue;
    private System.Random _rng;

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

        if (squareSprite == null) squareSprite = CreateRuntimeSquareSprite();
        if (circleSprite == null) circleSprite = CreateRuntimeCircleSprite();

        _zeroBounceMaterial = new PhysicsMaterial2D("InfiniteRunwayMat")
        {
            friction = 0f,
            bounciness = 0f
        };

        // 에디터 미리보기용 정적 오브젝트가 있다면 정리 후 런타임 무한 스트리머로 대체
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }

        if (targetPlane != null)
        {
            _startX = targetPlane.StartX;
            _groundTopY = targetPlane.GroundSurfaceY;
        }
        else
        {
            _startX = 0f;
            _groundTopY = -0.35f;
        }

        _rng = new System.Random(202612);

        UpdateGroundChunks(true);
        InitializeInfiniteClouds();
        InitializeAltitudeAtmosphereLines();
    }

    private void LateUpdate()
    {
        if (targetPlane == null) return;

        UpdateGroundChunks(false);
        UpdateInfiniteClouds();
        UpdateAltitudeAtmosphereLines();
    }

    private void UpdateGroundChunks(bool forceRebuild)
    {
        float chunkWidth = Mathf.Max(20f, flightData.groundChunkWidth);
        int halfSpan = Mathf.Max(2, flightData.groundChunkCount / 2);

        float focusX = targetPlane != null ? targetPlane.transform.position.x : _startX;
        int currentCenterIndex = Mathf.FloorToInt((focusX - _startX) / chunkWidth);

        if (!forceRebuild && currentCenterIndex == _lastCenterChunkIndex)
        {
            return;
        }

        _lastCenterChunkIndex = currentCenterIndex;
        int minIndex = currentCenterIndex - halfSpan;
        int maxIndex = currentCenterIndex + halfSpan;

        // 범위를 벗어난 지나간 바닥 청크 제거
        List<int> toRemove = new List<int>();
        foreach (var kvp in _activeGroundChunks)
        {
            if (kvp.Key < minIndex || kvp.Key > maxIndex)
            {
                Destroy(kvp.Value);
                toRemove.Add(kvp.Key);
            }
        }
        for (int i = 0; i < toRemove.Count; i++)
        {
            _activeGroundChunks.Remove(toRemove[i]);
        }

        // 새로 진입한 구간의 바닥 청크 생성
        for (int idx = minIndex; idx <= maxIndex; idx++)
        {
            if (!_activeGroundChunks.ContainsKey(idx))
            {
                GameObject chunk = CreateGroundChunk(idx, chunkWidth);
                _activeGroundChunks.Add(idx, chunk);
            }
        }
    }

    private GameObject CreateGroundChunk(int chunkIndex, float chunkWidth)
    {
        float chunkStartX = _startX + (chunkIndex * chunkWidth);
        float chunkCenterX = chunkStartX + (chunkWidth * 0.5f);
        float groundThickness = 12f;
        float groundCenterY = _groundTopY - (groundThickness * 0.5f);

        GameObject chunkRoot = new GameObject($"GroundChunk_{chunkIndex}");
        chunkRoot.transform.SetParent(transform);
        chunkRoot.transform.position = new Vector3(chunkCenterX, groundCenterY, 0f);
        chunkRoot.tag = "Ground";

        // 1. 활주로 아스팔트 표면 및 물리 콜라이더
        SpriteRenderer groundSr = chunkRoot.AddComponent<SpriteRenderer>();
        groundSr.sprite = squareSprite;
        groundSr.color = new Color(0.22f, 0.25f, 0.29f, 1f);
        groundSr.sortingOrder = 0;
        chunkRoot.transform.localScale = new Vector3(chunkWidth, groundThickness, 1f);

        BoxCollider2D col = chunkRoot.AddComponent<BoxCollider2D>();
        col.isTrigger = false;
        col.sharedMaterial = _zeroBounceMaterial;

        // 2. 활주로 상단 밝은 경계선
        GameObject topStripe = new GameObject("TopStripe");
        topStripe.transform.SetParent(transform);
        topStripe.transform.position = new Vector3(chunkCenterX, _groundTopY - 0.08f, 0f);
        topStripe.transform.localScale = new Vector3(chunkWidth, 0.16f, 1f);
        topStripe.transform.SetParent(chunkRoot.transform, true);

        SpriteRenderer stripeSr = topStripe.AddComponent<SpriteRenderer>();
        stripeSr.sprite = squareSprite;
        stripeSr.color = new Color(0.75f, 0.78f, 0.82f, 1f);
        stripeSr.sortingOrder = 1;

        // 3. 일정 간격 활주로 거리 표식 생성
        float interval = Mathf.Max(10f, flightData.markerInterval);
        float firstMarkerX = Mathf.Ceil(chunkStartX / interval) * interval;

        for (float mx = firstMarkerX; mx < chunkStartX + chunkWidth; mx += interval)
        {
            float distFromStart = mx - _startX;
            bool isStartPoint = Mathf.Abs(distFromStart) < 0.1f;
            bool isTakeoffZone = (distFromStart >= 100f && distFromStart <= 175f);

            float markerW = isStartPoint ? 0.6f : (isTakeoffZone ? 0.45f : 0.28f);
            float markerH = isStartPoint ? 0.8f : (isTakeoffZone ? 0.55f : 0.32f);

            GameObject marker = new GameObject($"Marker_{distFromStart:F0}m");
            marker.transform.position = new Vector3(mx, _groundTopY + (markerH * 0.5f), 0f);
            marker.transform.localScale = new Vector3(markerW, markerH, 1f);
            marker.transform.SetParent(chunkRoot.transform, true);

            SpriteRenderer mSr = marker.AddComponent<SpriteRenderer>();
            mSr.sprite = squareSprite;
            mSr.color = isStartPoint
                ? new Color(0.25f, 0.95f, 0.45f, 1f)
                : (isTakeoffZone ? new Color(1.0f, 0.82f, 0.2f, 1f) : new Color(0.92f, 0.94f, 0.96f, 0.88f));
            mSr.sortingOrder = 2;
        }

        return chunkRoot;
    }

    private void InitializeInfiniteClouds()
    {
        int count = Mathf.Max(10, flightData.cloudPoolCount);
        float rangeX = Mathf.Max(80f, flightData.cloudHorizontalRange);
        float minY = _groundTopY + flightData.cloudMinHeight;
        float maxY = _groundTopY + flightData.cloudMaxHeight;

        for (int i = 0; i < count; i++)
        {
            float cx = _startX + Mathf.Lerp(-rangeX, rangeX, (float)i / count) + NextRange(-8f, 8f);
            float cy = NextRange(minY, maxY);
            float scale = NextRange(2.4f, 5.6f);

            GameObject cloudGroup = new GameObject($"InfiniteCloud_{i}");
            cloudGroup.transform.SetParent(transform);
            cloudGroup.transform.position = new Vector3(cx, cy, 0f);

            CreateCloudPuff(cloudGroup.transform, new Vector3(0f, 0f, 0f), new Vector3(scale * 1.45f, scale * 0.65f, 1f), 0.78f);
            CreateCloudPuff(cloudGroup.transform, new Vector3(-scale * 0.45f, -scale * 0.08f, 0f), new Vector3(scale * 0.95f, scale * 0.5f, 1f), 0.72f);
            CreateCloudPuff(cloudGroup.transform, new Vector3(scale * 0.48f, -scale * 0.06f, 0f), new Vector3(scale * 1.05f, scale * 0.52f, 1f), 0.72f);

            _cloudPool.Add(cloudGroup.transform);
        }
    }

    private void UpdateInfiniteClouds()
    {
        float focusX = targetPlane.transform.position.x;
        float focusY = targetPlane.transform.position.y;
        float rangeX = Mathf.Max(80f, flightData.cloudHorizontalRange);
        float spanX = rangeX * 2f;

        float minY = _groundTopY + flightData.cloudMinHeight;
        float maxY = Mathf.Max(_groundTopY + flightData.cloudMaxHeight, focusY + 65f);

        for (int i = 0; i < _cloudPool.Count; i++)
        {
            Transform cloud = _cloudPool[i];
            Vector3 pos = cloud.position;

            // 비행기가 앞으로 나아가면 뒤로 벗어난 구름을 전방 끝으로 무한 재배치
            if (pos.x < focusX - rangeX)
            {
                pos.x += spanX;
                pos.y = NextRange(Mathf.Max(minY, focusY - 35f), maxY);
                cloud.position = pos;
            }
            else if (pos.x > focusX + rangeX)
            {
                pos.x -= spanX;
                pos.y = NextRange(Mathf.Max(minY, focusY - 35f), maxY);
                cloud.position = pos;
            }
        }
    }

    private void InitializeAltitudeAtmosphereLines()
    {
        // 고도 상승 시 속도감과 공간감을 주는 수평 기류 라인 풀링
        for (int i = 0; i < 18; i++)
        {
            GameObject streak = new GameObject($"AirStream_{i}");
            streak.transform.SetParent(transform);
            streak.transform.position = new Vector3(
                _startX + NextRange(-120f, 120f),
                _groundTopY + 15f + (i * 18f),
                0f
            );
            streak.transform.localScale = new Vector3(NextRange(4.5f, 11f), 0.08f, 1f);

            SpriteRenderer sr = streak.AddComponent<SpriteRenderer>();
            sr.sprite = squareSprite;
            sr.color = new Color(1f, 1f, 1f, 0.25f);
            sr.sortingOrder = -4;

            _highAltitudeBands.Add(streak.transform);
        }
    }

    private void UpdateAltitudeAtmosphereLines()
    {
        float focusX = targetPlane.transform.position.x;
        float focusY = targetPlane.transform.position.y;
        float rangeX = 140f;
        float rangeY = 90f;

        for (int i = 0; i < _highAltitudeBands.Count; i++)
        {
            Transform band = _highAltitudeBands[i];
            Vector3 pos = band.position;
            bool changed = false;

            if (pos.x < focusX - rangeX)
            {
                pos.x += rangeX * 2f;
                changed = true;
            }
            else if (pos.x > focusX + rangeX)
            {
                pos.x -= rangeX * 2f;
                changed = true;
            }

            if (pos.y < Mathf.Max(_groundTopY + 8f, focusY - rangeY))
            {
                pos.y = focusY + NextRange(20f, rangeY);
                changed = true;
            }
            else if (pos.y > focusY + rangeY)
            {
                pos.y = Mathf.Max(_groundTopY + 8f, focusY - NextRange(20f, rangeY));
                changed = true;
            }

            if (changed) band.position = pos;
        }
    }

    private void CreateCloudPuff(Transform parent, Vector3 localPos, Vector3 scale, float alpha)
    {
        GameObject puff = new GameObject("Puff");
        puff.transform.SetParent(parent);
        puff.transform.localPosition = localPos;
        puff.transform.localScale = scale;

        SpriteRenderer sr = puff.AddComponent<SpriteRenderer>();
        sr.sprite = circleSprite;
        sr.color = new Color(1f, 1f, 1f, alpha);
        sr.sortingOrder = -5;
    }

    private float NextRange(float min, float max)
    {
        return min + ((float)_rng.NextDouble() * (max - min));
    }

    private Sprite CreateRuntimeSquareSprite()
    {
        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] cols = new Color[16];
        for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
        tex.SetPixels(cols);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
    }

    private Sprite CreateRuntimeCircleSprite()
    {
        int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] cols = new Color[size * size];
        float c = (size - 1) * 0.5f;
        float r = size * 0.48f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                float a = Mathf.Clamp01((r - d) * 1.5f);
                cols[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(cols);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
