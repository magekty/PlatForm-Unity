#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class FlightSimSceneBuilder
{
    private const string DataFolder = "Assets/Data";
    private const string DefaultDataPath = DataFolder + "/DefaultFlightData.asset";

    private const string SpriteFolder = "Assets/GeneratedSprites";
    private const string SquarePath = SpriteFolder + "/FlightSquare.png";
    private const string TrianglePath = SpriteFolder + "/FlightTriangle.png";
    private const string CirclePath = SpriteFolder + "/FlightCircle.png";

    [MenuItem("Tools/Setup 2D Flight Simulation")]
    public static void BuildFlightSimulationScene()
    {
        Type dataSoType = Type.GetType("FlightDataSO, Assembly-CSharp");
        Type planeControllerType = Type.GetType("PlaneController, Assembly-CSharp");
        Type cameraControllerType = Type.GetType("FlightCameraController, Assembly-CSharp");
        Type streamerType = Type.GetType("InfiniteWorldStreamer, Assembly-CSharp");

        if (dataSoType == null || planeControllerType == null || cameraControllerType == null || streamerType == null)
        {
            EditorUtility.DisplayDialog(
                "스크립트 컴파일/폴더 위치 확인",
                "런타임 스크립트 4종(FlightDataSO.cs, PlaneController.cs, FlightCameraController.cs, InfiniteWorldStreamer.cs)을 'Assets/Scripts/' 폴더에 넣고, 'FlightSimSceneBuilder.cs'만 'Assets/Editor/' 폴더에 넣은 뒤 다시 실행해 주세요.",
                "확인"
            );
            return;
        }

        EnsureGroundTagExists();
        ScriptableObject flightDataAsset = GetOrCreateFlightDataAsset(dataSoType);

        Sprite squareSprite = GetOrCreateSquareSprite();
        Sprite triangleSprite = GetOrCreateTriangleSprite();
        Sprite circleSprite = GetOrCreateCircleSprite();

        DestroyExistingByName("FlightSimEnvironment");
        DestroyExistingByName("Plane");
        DestroyExistingByName("Runway");

        float baseOrthoSize = GetFloatField(flightDataAsset, "baseCameraOrthoSize", 6.5f);
        float baseLookAheadX = GetFloatField(flightDataAsset, "baseLookAheadX", 3.5f);
        float verticalOffset = GetFloatField(flightDataAsset, "verticalOffset", 1.6f);

        // 1. 비행기(Plane)를 월드 원점 (0, 0, 0)에 정확히 배치
        float planeColliderHeight = 0.7f;
        Vector3 planeStartPos = new Vector3(0f, 0f, 0f);
        float groundTopY = planeStartPos.y - (planeColliderHeight * 0.5f); // -0.35

        GameObject plane = new GameObject("Plane");
        plane.transform.position = planeStartPos;

        Rigidbody2D rb = plane.AddComponent<Rigidbody2D>();
        rb.gravityScale = 1.0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        BoxCollider2D planeCol = plane.AddComponent<BoxCollider2D>();
        planeCol.size = new Vector2(2.2f, planeColliderHeight);

        Component planeCtrl = plane.AddComponent(planeControllerType);
        SetObjectField(planeCtrl, "flightData", flightDataAsset);

        CreatePlanePart(plane.transform, "Fuselage", squareSprite, new Vector3(0f, 0f, 0f), 0f, new Vector3(1.65f, 0.45f, 1f), new Color(0.18f, 0.48f, 0.92f, 1f), 5);
        CreatePlanePart(plane.transform, "Cockpit", squareSprite, new Vector3(0.32f, 0.24f, 0f), 0f, new Vector3(0.55f, 0.24f, 1f), new Color(0.65f, 0.92f, 1.0f, 1f), 6);
        CreatePlanePart(plane.transform, "Nose", triangleSprite, new Vector3(1.08f, 0f, 0f), -90f, new Vector3(0.45f, 0.55f, 1f), new Color(0.92f, 0.26f, 0.24f, 1f), 5);
        CreatePlanePart(plane.transform, "MainWing", squareSprite, new Vector3(-0.05f, -0.05f, 0f), 0f, new Vector3(0.85f, 0.16f, 1f), new Color(0.92f, 0.95f, 0.98f, 1f), 7);
        CreatePlanePart(plane.transform, "TailFin", triangleSprite, new Vector3(-0.72f, 0.36f, 0f), 0f, new Vector3(0.42f, 0.48f, 1f), new Color(0.14f, 0.38f, 0.78f, 1f), 4);

        // 2. 무한 배경 및 바닥 스트리머(InfiniteWorldStreamer) 구성
        GameObject envRoot = new GameObject("FlightSimEnvironment");
        envRoot.transform.position = Vector3.zero;

        Component streamerComp = envRoot.AddComponent(streamerType);
        SetObjectField(streamerComp, "targetPlane", planeCtrl);
        SetObjectField(streamerComp, "flightData", flightDataAsset);
        SetObjectField(streamerComp, "squareSprite", squareSprite);
        SetObjectField(streamerComp, "circleSprite", circleSprite);

        // 에디터 Scene 뷰에서도 즉시 위치 확인이 가능하도록 초기 미리보기 바닥 생성 (Play 시 자동 무한 전환)
        GameObject previewGround = new GameObject("EditorPreviewRunway");
        previewGround.transform.SetParent(envRoot.transform);
        previewGround.transform.position = new Vector3(0f, groundTopY - 6f, 0f);
        previewGround.transform.localScale = new Vector3(120f, 12f, 1f);
        previewGround.tag = "Ground";

        SpriteRenderer previewSr = previewGround.AddComponent<SpriteRenderer>();
        previewSr.sprite = squareSprite;
        previewSr.color = new Color(0.22f, 0.25f, 0.29f, 1f);
        previewSr.sortingOrder = 0;

        previewGround.AddComponent<BoxCollider2D>();

        // 3. 메인 카메라(Main Camera) 설정 및 연결
        Camera mainCam = Camera.main;
        if (mainCam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            mainCam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
        }

        mainCam.orthographic = true;
        mainCam.orthographicSize = baseOrthoSize;
        mainCam.backgroundColor = new Color(0.43f, 0.71f, 1.0f, 1f);
        mainCam.transform.position = new Vector3(planeStartPos.x + baseLookAheadX, planeStartPos.y + verticalOffset, -10f);

        Component camCtrl = mainCam.GetComponent(cameraControllerType);
        if (camCtrl == null)
        {
            camCtrl = mainCam.gameObject.AddComponent(cameraControllerType);
        }

        SetObjectField(camCtrl, "targetPlane", planeCtrl);
        SetObjectField(camCtrl, "flightData", flightDataAsset);

        EditorUtility.SetDirty(plane);
        EditorUtility.SetDirty(envRoot);
        EditorUtility.SetDirty(mainCam.gameObject);
        EditorUtility.SetDirty(flightDataAsset);
        AssetDatabase.SaveAssets();

        Selection.activeGameObject = plane;

        EditorUtility.DisplayDialog(
            "무한 2D 비행 시뮬레이션 세팅 완료",
            "1. 비행기 시작점(0, 0, 0)과 바닥 표면이 오차 없이 밀착되었습니다." +
            "2. 무한 바닥 및 배경 구름 스트리머(InfiniteWorldStreamer)가 연결되었습니다." +
            "3. Space 홀드로 가속하면 일정 속도 도달 시 자동으로 부유하며 이륙합니다.",
            "확인"
        );
    }

    private static ScriptableObject GetOrCreateFlightDataAsset(Type dataSoType)
    {
        if (!Directory.Exists(DataFolder)) Directory.CreateDirectory(DataFolder);

        ScriptableObject existing = AssetDatabase.LoadAssetAtPath(DefaultDataPath, dataSoType) as ScriptableObject;
        if (existing != null)
        {
            return existing;
        }

        ScriptableObject instance = ScriptableObject.CreateInstance(dataSoType);
        AssetDatabase.CreateAsset(instance, DefaultDataPath);
        AssetDatabase.ImportAsset(DefaultDataPath);
        return instance;
    }

    private static float GetFloatField(object target, string fieldName, float fallback)
    {
        if (target == null) return fallback;
        var field = target.GetType().GetField(fieldName);
        if (field != null && field.FieldType == typeof(float))
        {
            return (float)field.GetValue(target);
        }
        return fallback;
    }

    private static void SetObjectField(object target, string fieldName, object value)
    {
        if (target == null) return;
        var field = target.GetType().GetField(fieldName);
        if (field != null)
        {
            field.SetValue(target, value);
        }
    }

    private static void CreatePlanePart(Transform parent, string partName, Sprite sprite, Vector3 localPos, float rotZ, Vector3 scale, Color color, int sortingOrder)
    {
        GameObject part = new GameObject(partName);
        part.transform.SetParent(parent);
        part.transform.localPosition = localPos;
        part.transform.localRotation = Quaternion.Euler(0f, 0f, rotZ);
        part.transform.localScale = scale;

        SpriteRenderer sr = part.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
    }

    private static void DestroyExistingByName(string objName)
    {
        GameObject existing = GameObject.Find(objName);
        if (existing != null)
        {
            UnityEngine.Object.DestroyImmediate(existing);
        }
    }

    private static void EnsureGroundTagExists()
    {
        UnityEngine.Object[] tagManagerAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (tagManagerAssets == null || tagManagerAssets.Length == 0) return;

        SerializedObject tagManager = new SerializedObject(tagManagerAssets[0]);
        SerializedProperty tagsProp = tagManager.FindProperty("tags");
        if (tagsProp == null) return;

        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            if (tagsProp.GetArrayElementAtIndex(i).stringValue == "Ground")
            {
                return;
            }
        }

        tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
        tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = "Ground";
        tagManager.ApplyModifiedProperties();
    }

    private static Sprite GetOrCreateSquareSprite()
    {
        if (!Directory.Exists(SpriteFolder)) Directory.CreateDirectory(SpriteFolder);

        if (!File.Exists(SquarePath))
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(SquarePath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        return ImportAsSprite(SquarePath);
    }

    private static Sprite GetOrCreateTriangleSprite()
    {
        if (!Directory.Exists(SpriteFolder)) Directory.CreateDirectory(SpriteFolder);

        if (!File.Exists(TrianglePath))
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float progress = (float)y / (size - 1);
                float halfWidth = (1f - progress) * (size * 0.5f);
                float center = (size - 1) * 0.5f;

                for (int x = 0; x < size; x++)
                {
                    bool inside = Mathf.Abs(x - center) <= halfWidth;
                    pixels[y * size + x] = inside ? Color.white : new Color(1f, 1f, 1f, 0f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(TrianglePath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        return ImportAsSprite(TrianglePath);
    }

    private static Sprite GetOrCreateCircleSprite()
    {
        if (!Directory.Exists(SpriteFolder)) Directory.CreateDirectory(SpriteFolder);

        if (!File.Exists(CirclePath))
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            float center = (size - 1) * 0.5f;
            float radius = size * 0.48f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    float alpha = Mathf.Clamp01((radius - dist) * 1.5f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(CirclePath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        return ImportAsSprite(CirclePath);
    }

    private static Sprite ImportAsSprite(string assetPath)
    {
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null && importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 64f;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }
}
#endif
