using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ModAlienFx : MonoBehaviour
{
    private class SparkParticle
    {
        public GameObject Go;
        public SpriteRenderer Sr;
        public Vector2 Pos;
        public Vector2 Vel;
        public float Life;
        public float MaxLife;
        public Color BaseColor;
    }

    private class ShockwaveRing
    {
        public GameObject Go;
        public SpriteRenderer Sr;
        public float StartScale;
        public float EndScale;
        public float Life;
        public float MaxLife;
        public Color BaseColor;
    }

    private class FloatingLabel
    {
        public Text TextComp;
        public RectTransform Rt;
        public Vector2 WorldPos;
        public float Life;
        public float MaxLife;
        public Color BaseColor;
    }

    private readonly List<SparkParticle> _sparks = new List<SparkParticle>();
    private readonly List<ShockwaveRing> _rings = new List<ShockwaveRing>();
    private readonly List<FloatingLabel> _labels = new List<FloatingLabel>();

    private float _shakeTimer;
    private float _shakeDuration;
    private float _shakeMagnitude;
    private Vector3 _lastShakeOffset;

    private int _lastWeaponIndex;

    // Banner & Floating Text Canvas
    private Canvas _canvas;
    private GameObject _bannerPanel;
    private RectTransform _bannerRt;
    private Text _bannerTitleText;
    private Text _bannerSubText;
    private float _bannerTimer;
    private const float BannerDuration = 2.5f;

    private Sprite _rectSprite;
    private Sprite _circleSprite;

    private void OnEnable()
    {
        EventBus.Subscribe<EvtStartStage>(OnStartStage);
        EventBus.Subscribe<EvtGameOver>(OnGameOver);
        EventBus.Subscribe<EvtWeaponImpact>(OnWeaponImpact);
        EventBus.Subscribe<EvtFlarePulse>(OnFlarePulse);
        EventBus.Subscribe<EvtScannerPulse>(OnScannerPulse);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<EvtStartStage>(OnStartStage);
        EventBus.Unsubscribe<EvtGameOver>(OnGameOver);
        EventBus.Unsubscribe<EvtWeaponImpact>(OnWeaponImpact);
        EventBus.Unsubscribe<EvtFlarePulse>(OnFlarePulse);
        EventBus.Unsubscribe<EvtScannerPulse>(OnScannerPulse);
    }

    private void Start()
    {
        BuildUI();
        if (_bannerPanel != null) _bannerPanel.SetActive(false);
    }

    private void OnStartStage(EvtStartStage evt)
    {
        ClearAllEffects();
        _lastWeaponIndex = GameData.ActiveWeaponIndex;
        _bannerTimer = 0f;
        if (_bannerPanel != null) _bannerPanel.SetActive(false);
    }

    private void OnGameOver(EvtGameOver evt)
    {
        _shakeTimer = 0f;
        ResetCameraShakeOffset();
    }

    private void BuildUI()
    {
        if (GameCore.Instance == null) return;

        _canvas = GameCore.Instance.CreateCanvas("Canvas_ModAlienFx", 95);

        _bannerPanel = new GameObject("WeaponUnlockBanner");
        _bannerPanel.transform.SetParent(_canvas.transform, false);
        _bannerRt = _bannerPanel.AddComponent<RectTransform>();
        _bannerRt.anchorMin = new Vector2(0.5f, 1f);
        _bannerRt.anchorMax = new Vector2(0.5f, 1f);
        _bannerRt.pivot = new Vector2(0.5f, 1f);
        _bannerRt.anchoredPosition = new Vector2(0f, -135f);
        _bannerRt.sizeDelta = new Vector2(560f, 84f);

        Image bg = _bannerPanel.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.11f, 0.17f, 0.90f);

        _bannerTitleText = GameCore.Instance.CreateText(
            _bannerPanel.transform,
            "SPECIAL WEAPON UNLOCKED",
            17,
            TextAnchor.MiddleCenter,
            new Color(1f, 0.85f, 0.25f, 1f)
        );
        SetRect(_bannerTitleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(520f, 26f));

        _bannerSubText = GameCore.Instance.CreateText(
            _bannerPanel.transform,
            "",
            24,
            TextAnchor.MiddleCenter,
            Color.white
        );
        SetRect(_bannerSubText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(520f, 34f));
    }

    private void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
    }

    private void EnsureSprites()
    {
        if (GameCore.Instance == null) return;
        if (_rectSprite == null) _rectSprite = GameCore.Instance.CreateRectSprite(16, 16, Color.white);
        if (_circleSprite == null) _circleSprite = GameCore.Instance.CreateCircleSprite(48, Color.white);
    }

    private void Update()
    {
        if (GameCore.Instance == null) return;

        float realDt = GameCore.Instance.RealDt;
        if (realDt <= 0f) return;

        CheckWeaponUnlockBanner();
        UpdateSparks(realDt);
        UpdateRings(realDt);
        UpdateFloatingLabels(realDt);
        UpdateBanner(realDt);
    }

    private void LateUpdate()
    {
        if (GameCore.Instance == null) return;
        UpdateCameraShake(GameCore.Instance.RealDt);
    }

    private void CheckWeaponUnlockBanner()
    {
        int currentIdx = GameData.ActiveWeaponIndex;
        if (currentIdx != _lastWeaponIndex)
        {
            _lastWeaponIndex = currentIdx;
            if (currentIdx == 1)
            {
                TriggerWeaponBanner("6연장 베지어 유도 미사일 (BEZIER MISSILE)", new Color(1f, 0.55f, 0.20f, 1f));
            }
            else if (currentIdx == 2)
            {
                TriggerWeaponBanner("외적 에너지 아크 절단기 (CROSS ARC)", new Color(0.95f, 0.35f, 1f, 1f));
            }
            else if (currentIdx == 3)
            {
                TriggerWeaponBanner("3D 곡사 집속 폭격탄 (CLUSTER 3D)", new Color(1f, 0.85f, 0.22f, 1f));
            }
        }
    }

    private void TriggerWeaponBanner(string weaponLabel, Color accentColor)
    {
        if (_bannerPanel == null) return;

        _bannerPanel.SetActive(true);
        _bannerTimer = BannerDuration;
        if (_bannerSubText != null)
        {
            _bannerSubText.text = weaponLabel;
            _bannerSubText.color = accentColor;
        }
    }

    private void UpdateBanner(float realDt)
    {
        if (_bannerPanel == null || !_bannerPanel.activeSelf) return;

        _bannerTimer -= realDt;
        if (_bannerTimer <= 0f)
        {
            _bannerPanel.SetActive(false);
            return;
        }

        float elapsed = BannerDuration - _bannerTimer;
        float slideT = Mathf.Clamp01(elapsed / 0.32f);
        float easeOut = 1f - (1f - slideT) * (1f - slideT);
        float yPos = Mathf.Lerp(-85f, -135f, easeOut);
        _bannerRt.anchoredPosition = new Vector2(0f, yPos);
    }

    private void OnWeaponImpact(EvtWeaponImpact evt)
    {
        EnsureSprites();

        if (evt.isHeavy)
        {
            // 0.07s Hitstop at 0.2 timeScale
            if (GameCore.Instance != null)
            {
                GameCore.Instance.SetTimeScale(0.2f, 0.07f);
            }

            StartCameraShake(0.26f, 0.42f);

            Color heavyCol = new Color(1f, 0.45f, 0.20f, 1f);
            SpawnShockwave(evt.pos, 0.5f, 5.2f, 0.32f, heavyCol);
            SpawnShockwave(evt.pos, 0.3f, 3.4f, 0.24f, new Color(1f, 0.90f, 0.45f, 1f));
            SpawnSparkBurst(evt.pos, 18, 9.5f, 0.38f, heavyCol);

            if (evt.damage > 0f)
            {
                SpawnFloatingText(evt.pos + new Vector2(0f, 0.6f), $"-{evt.damage:F0}!", new Color(1f, 0.38f, 0.22f, 1f));
            }
        }
        else
        {
            StartCameraShake(0.10f, 0.14f);

            Color lightCol = new Color(0.25f, 0.95f, 1f, 1f);
            SpawnShockwave(evt.pos, 0.25f, 1.8f, 0.18f, lightCol);
            SpawnSparkBurst(evt.pos, 8, 6.0f, 0.24f, lightCol);

            if (evt.damage > 0f)
            {
                SpawnFloatingText(evt.pos + new Vector2(0f, 0.4f), $"-{evt.damage:F0}", new Color(0.45f, 0.96f, 1f, 1f));
            }
        }
    }

    private void OnFlarePulse(EvtFlarePulse evt)
    {
        EnsureSprites();

        StartCameraShake(0.22f, 0.30f);

        Color empCol = new Color(0.30f, 0.88f, 1f, 1f);
        SpawnShockwave(evt.pos, 0.6f, evt.radius * 2f, 0.42f, empCol);
        SpawnShockwave(evt.pos, 0.3f, evt.radius * 1.35f, 0.30f, Color.white);
        SpawnSparkBurst(evt.pos, 22, 11.0f, 0.45f, empCol);
        SpawnFloatingText(evt.pos + new Vector2(0f, 0.9f), "EMP FLARE!", empCol);
    }

    private void OnScannerPulse(EvtScannerPulse evt)
    {
        EnsureSprites();

        Color scanCol = new Color(0f, 1f, 0.55f, 0.55f);
        SpawnShockwave(evt.pos, 0.5f, evt.radius * 1.4f, 0.55f, scanCol);
    }

    private void StartCameraShake(float duration, float magnitude)
    {
        _shakeDuration = Mathf.Max(_shakeDuration, duration);
        _shakeTimer = Mathf.Max(_shakeTimer, duration);
        _shakeMagnitude = Mathf.Max(_shakeMagnitude, magnitude);
    }

    private void UpdateCameraShake(float realDt)
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        ResetCameraShakeOffset();

        if (_shakeTimer > 0f && _shakeDuration > 0f)
        {
            _shakeTimer = Mathf.Max(0f, _shakeTimer - realDt);
            float ratio = Mathf.Clamp01(_shakeTimer / _shakeDuration);
            float easedMag = _shakeMagnitude * (ratio * ratio);

            Vector2 rnd = Random.insideUnitCircle * easedMag;
            _lastShakeOffset = new Vector3(rnd.x, rnd.y, 0f);
            cam.transform.position += _lastShakeOffset;

            if (_shakeTimer <= 0f)
            {
                _shakeDuration = 0f;
                _shakeMagnitude = 0f;
            }
        }
    }

    private void ResetCameraShakeOffset()
    {
        Camera cam = Camera.main;
        if (cam != null && _lastShakeOffset.sqrMagnitude > 0f)
        {
            cam.transform.position -= _lastShakeOffset;
            _lastShakeOffset = Vector3.zero;
        }
    }

    private void SpawnSparkBurst(Vector2 origin, int count, float maxSpeed, float life, Color color)
    {
        if (_rectSprite == null) return;

        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float speed = Random.Range(maxSpeed * 0.35f, maxSpeed);
            Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;

            GameObject go = new GameObject("fx_spark");
            go.transform.position = new Vector3(origin.x, origin.y, 0f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
            go.transform.localScale = new Vector3(0.32f, 0.10f, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _rectSprite;
            sr.color = color;
            sr.sortingOrder = 14;

            _sparks.Add(new SparkParticle
            {
                Go = go,
                Sr = sr,
                Pos = origin,
                Vel = vel,
                Life = life,
                MaxLife = life,
                BaseColor = color
            });
        }
    }

    private void SpawnShockwave(Vector2 origin, float startScale, float endScale, float life, Color color)
    {
        if (_circleSprite == null) return;

        GameObject go = new GameObject("fx_shockwave");
        go.transform.position = new Vector3(origin.x, origin.y, 0f);
        go.transform.localScale = new Vector3(startScale, startScale, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _circleSprite;
        sr.color = new Color(color.r, color.g, color.b, 0.55f);
        sr.sortingOrder = 13;

        _rings.Add(new ShockwaveRing
        {
            Go = go,
            Sr = sr,
            StartScale = startScale,
            EndScale = endScale,
            Life = life,
            MaxLife = life,
            BaseColor = color
        });
    }

    private void SpawnFloatingText(Vector2 worldPos, string message, Color color)
    {
        if (GameCore.Instance == null || _canvas == null) return;

        Text txt = GameCore.Instance.CreateText(_canvas.transform, message, 22, TextAnchor.MiddleCenter, color);
        RectTransform rt = txt.rectTransform;
        rt.sizeDelta = new Vector2(260f, 40f);

        _labels.Add(new FloatingLabel
        {
            TextComp = txt,
            Rt = rt,
            WorldPos = worldPos,
            Life = 0.75f,
            MaxLife = 0.75f,
            BaseColor = color
        });
    }

    private void UpdateSparks(float realDt)
    {
        for (int i = _sparks.Count - 1; i >= 0; i--)
        {
            SparkParticle p = _sparks[i];
            if (p.Go == null)
            {
                _sparks.RemoveAt(i);
                continue;
            }

            p.Life -= realDt;
            if (p.Life <= 0f)
            {
                Destroy(p.Go);
                _sparks.RemoveAt(i);
                continue;
            }

            p.Vel *= Mathf.Exp(-6f * realDt);
            p.Pos += p.Vel * realDt;
            p.Go.transform.position = new Vector3(p.Pos.x, p.Pos.y, 0f);

            float ratio = Mathf.Clamp01(p.Life / p.MaxLife);
            Color c = p.BaseColor;
            c.a = ratio;
            p.Sr.color = c;
        }
    }

    private void UpdateRings(float realDt)
    {
        for (int i = _rings.Count - 1; i >= 0; i--)
        {
            ShockwaveRing r = _rings[i];
            if (r.Go == null)
            {
                _rings.RemoveAt(i);
                continue;
            }

            r.Life -= realDt;
            if (r.Life <= 0f)
            {
                Destroy(r.Go);
                _rings.RemoveAt(i);
                continue;
            }

            float u = 1f - Mathf.Clamp01(r.Life / r.MaxLife);
            float easeOut = 1f - (1f - u) * (1f - u);
            float scale = Mathf.Lerp(r.StartScale, r.EndScale, easeOut);
            r.Go.transform.localScale = new Vector3(scale, scale, 1f);

            Color c = r.BaseColor;
            c.a = (1f - u) * 0.45f;
            r.Sr.color = c;
        }
    }

    private void UpdateFloatingLabels(float realDt)
    {
        Camera cam = Camera.main;
        for (int i = _labels.Count - 1; i >= 0; i--)
        {
            FloatingLabel lbl = _labels[i];
            if (lbl.TextComp == null)
            {
                _labels.RemoveAt(i);
                continue;
            }

            lbl.Life -= realDt;
            if (lbl.Life <= 0f)
            {
                Destroy(lbl.TextComp.gameObject);
                _labels.RemoveAt(i);
                continue;
            }

            lbl.WorldPos += new Vector2(0f, 1.4f * realDt);
            if (cam != null)
            {
                Vector3 screenPos = cam.WorldToScreenPoint(new Vector3(lbl.WorldPos.x, lbl.WorldPos.y, 0f));
                lbl.Rt.position = screenPos;
            }

            float ratio = Mathf.Clamp01(lbl.Life / lbl.MaxLife);
            Color c = lbl.BaseColor;
            c.a = ratio;
            lbl.TextComp.color = c;
        }
    }

    private void ClearAllEffects()
    {
        for (int i = 0; i < _sparks.Count; i++) if (_sparks[i].Go != null) Destroy(_sparks[i].Go);
        _sparks.Clear();

        for (int i = 0; i < _rings.Count; i++) if (_rings[i].Go != null) Destroy(_rings[i].Go);
        _rings.Clear();

        for (int i = 0; i < _labels.Count; i++) if (_labels[i].TextComp != null) Destroy(_labels[i].TextComp.gameObject);
        _labels.Clear();

        _shakeTimer = 0f;
        ResetCameraShakeOffset();
    }
}
