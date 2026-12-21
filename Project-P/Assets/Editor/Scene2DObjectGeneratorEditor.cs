using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Unity 에디터 모드에서 2D 게임오브젝트와 컴포넌트(SpriteRenderer, Rigidbody2D, Collider2D, PhysicsMaterial2D)를
/// 생성하고 속성값까지 적용하여 현재 씬(Hierarchy)에 배치하는 에디터 스크립트입니다.
/// 반드시 'Assets/Editor' 폴더 안에 위치해야 합니다.
/// </summary>
public class Scene2DObjectGeneratorEditor : EditorWindow
{
    private const string AssetFolder = "Assets/Generated2DAssets";

    private string _rootName = "Generated_2D_Stage";
    private float _ballMass = 1.5f;
    private float _ballGravity = 1.0f;
    private float _ballBounciness = 0.65f;
    private int _blockRows = 3;
    private int _blockCols = 3;

    [MenuItem("Tools/2D Scene Builder/Open 2D Object Generator Window")]
    public static void ShowWindow()
    {
        GetWindow<Scene2DObjectGeneratorEditor>("2D Object Generator");
    }

    [MenuItem("Tools/2D Scene Builder/Generate 2D Scene Immediately")]
    public static void GenerateDefaultScene()
    {
        GenerateSceneObjects("Generated_2D_Stage", 1.5f, 1.0f, 0.65f, 3, 3);
    }

    private void OnGUI()
    {
        GUILayout.Label("2D 씬 오브젝트 자동 생성기", EditorStyles.boldLabel);
        EditorGUILayout.Space(6);

        _rootName = EditorGUILayout.TextField("부모 오브젝트 이름", _rootName);

        EditorGUILayout.Space(6);
        GUILayout.Label("투사체(구체) 물리 속성", EditorStyles.boldLabel);
        _ballMass = EditorGUILayout.FloatField("Mass (질량)", _ballMass);
        _ballGravity = EditorGUILayout.FloatField("Gravity Scale (중력)", _ballGravity);
        _ballBounciness = EditorGUILayout.Slider("Bounciness (탄성)", _ballBounciness, 0f, 1f);

        EditorGUILayout.Space(6);
        GUILayout.Label("타겟 블록 배열 설정", EditorStyles.boldLabel);
        _blockRows = EditorGUILayout.IntSlider("행(Rows) 개수", _blockRows, 1, 6);
        _blockCols = EditorGUILayout.IntSlider("열(Cols) 개수", _blockCols, 1, 6);

        EditorGUILayout.Space(12);
        if (GUILayout.Button("현재 씬에 2D 오브젝트 생성하기", GUILayout.Height(36)))
        {
            GenerateSceneObjects(_rootName, _ballMass, _ballGravity, _ballBounciness, _blockRows, _blockCols);
        }
    }

    public static void GenerateSceneObjects(
        string rootName,
        float ballMass,
        float ballGravity,
        float ballBounciness,
        int rows,
        int cols)
    {
        EnsureAssetDirectory();

        // 1. 씬 저장 후에도 유지되도록 에셋 폴더에 기본 스프라이트와 물리 재질 생성
        Sprite squareSprite = GetOrCreateSquareSprite();
        Sprite circleSprite = GetOrCreateCircleSprite();
        PhysicsMaterial2D wallMat = GetOrCreatePhysicsMaterial("Mat_Wall", 0.5f, 0.4f);
        PhysicsMaterial2D ballMat = GetOrCreatePhysicsMaterial("Mat_Ball", ballBounciness, 0.1f);
        PhysicsMaterial2D blockMat = GetOrCreatePhysicsMaterial("Mat_Block", 0.2f, 0.5f);

        // 2. 메인 카메라 2D 세팅
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            Undo.RecordObject(mainCam, "Configure 2D Camera");
            Undo.RecordObject(mainCam.transform, "Move 2D Camera");
            mainCam.orthographic = true;
            mainCam.orthographicSize = 10.0f;
            mainCam.transform.position = new Vector3(0f, 0f, -10f);
            mainCam.backgroundColor = new Color(0.09f, 0.11f, 0.15f, 1f);
        }

        // 3. 최상위 부모 오브젝트 생성 (Ctrl+Z 실행 취소 지원)
        GameObject root = new GameObject(string.IsNullOrWhiteSpace(rootName) ? "Generated_2D_Stage" : rootName);
        Undo.RegisterCreatedObjectUndo(root, "Create 2D Stage Root");

        // 4. 바닥 및 좌우 벽 생성 (Static Rigidbody2D + BoxCollider2D)
        CreateBoxObject(
            parent: root.transform,
            objName: "Ground",
            position: new Vector2(0f, -7.5f),
            size: new Vector2(28f, 1.5f),
            color: new Color(0.28f, 0.33f, 0.40f, 1f),
            sprite: squareSprite,
            bodyType: RigidbodyType2D.Static,
            mass: 1f,
            gravityScale: 0f,
            physMat: wallMat,
            sortingOrder: 1
        );

        CreateBoxObject(
            parent: root.transform,
            objName: "LeftWall",
            position: new Vector2(-13.5f, 0f),
            size: new Vector2(1.2f, 16f),
            color: new Color(0.28f, 0.33f, 0.40f, 1f),
            sprite: squareSprite,
            bodyType: RigidbodyType2D.Static,
            mass: 1f,
            gravityScale: 0f,
            physMat: wallMat,
            sortingOrder: 1
        );

        CreateBoxObject(
            parent: root.transform,
            objName: "RightWall",
            position: new Vector2(13.5f, 0f),
            size: new Vector2(1.2f, 16f),
            color: new Color(0.28f, 0.33f, 0.40f, 1f),
            sprite: squareSprite,
            bodyType: RigidbodyType2D.Static,
            mass: 1f,
            gravityScale: 0f,
            physMat: wallMat,
            sortingOrder: 1
        );

        // 5. 투사체(원형 2D 오브젝트) 생성 (Dynamic Rigidbody2D + CircleCollider2D)
        CreateCircleObject(
            parent: root.transform,
            objName: "PhysicsBall",
            position: new Vector2(-8.5f, -3.5f),
            diameter: 1.0f,
            color: new Color(0.25f, 0.85f, 1.0f, 1f),
            sprite: circleSprite,
            bodyType: RigidbodyType2D.Dynamic,
            mass: ballMass,
            gravityScale: ballGravity,
            physMat: ballMat,
            sortingOrder: 5
        );

        // 6. 파괴/충돌 대상 블록 그리드 생성 (Dynamic Rigidbody2D + BoxCollider2D)
        float startX = 3.0f;
        float startY = -5.8f;
        float spacingX = 2.1f;
        float spacingY = 1.55f;

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                bool isCore = (r == 0 && c == cols / 2);
                string blockName = isCore ? $"TargetCore_{r}_{c}" : $"DynamicBlock_{r}_{c}";
                Color blockColor = isCore
                    ? new Color(1.0f, 0.22f, 0.38f, 1f)
                    : new Color(0.60f, 0.82f, 0.95f, 1f);

                Vector2 pos = new Vector2(startX + c * spacingX, startY + r * spacingY);
                Vector2 size = isCore ? new Vector2(1.3f, 1.3f) : new Vector2(1.8f, 1.3f);

                CreateBoxObject(
                    parent: root.transform,
                    objName: blockName,
                    position: pos,
                    size: size,
                    color: blockColor,
                    sprite: squareSprite,
                    bodyType: RigidbodyType2D.Dynamic,
                    mass: isCore ? 1.5f : 2.0f,
                    gravityScale: 1.0f,
                    physMat: blockMat,
                    sortingOrder: isCore ? 4 : 3
                );
            }
        }

        Selection.activeGameObject = root;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log($"[2D Scene Builder] '{root.name}' 및 하위 2D 오브젝트 생성이 완료되었습니다.");
    }

    private static GameObject CreateBoxObject(
        Transform parent,
        string objName,
        Vector2 position,
        Vector2 size,
        Color color,
        Sprite sprite,
        RigidbodyType2D bodyType,
        float mass,
        float gravityScale,
        PhysicsMaterial2D physMat,
        int sortingOrder)
    {
        GameObject go = new GameObject(objName);
        Undo.RegisterCreatedObjectUndo(go, $"Create {objName}");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(position.x, position.y, 0f);
        go.transform.localScale = new Vector3(size.x, size.y, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
        Material defaultSpriteMat = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        if (defaultSpriteMat != null)
        {
            sr.sharedMaterial = defaultSpriteMat;
        }

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = bodyType;
        rb.mass = mass;
        rb.gravityScale = gravityScale;
        rb.linearDamping = 0.05f;
        rb.angularDamping = 0.05f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.size = Vector2.one;
        col.sharedMaterial = physMat;

        return go;
    }

    private static GameObject CreateCircleObject(
        Transform parent,
        string objName,
        Vector2 position,
        float diameter,
        Color color,
        Sprite sprite,
        RigidbodyType2D bodyType,
        float mass,
        float gravityScale,
        PhysicsMaterial2D physMat,
        int sortingOrder)
    {
        GameObject go = new GameObject(objName);
        Undo.RegisterCreatedObjectUndo(go, $"Create {objName}");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(position.x, position.y, 0f);
        go.transform.localScale = new Vector3(diameter, diameter, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
        Material defaultSpriteMat = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        if (defaultSpriteMat != null)
        {
            sr.sharedMaterial = defaultSpriteMat;
        }

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = bodyType;
        rb.mass = mass;
        rb.gravityScale = gravityScale;
        rb.linearDamping = 0.02f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.5f;
        col.sharedMaterial = physMat;

        return go;
    }

    private static void EnsureAssetDirectory()
    {
        if (!AssetDatabase.IsValidFolder(AssetFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Generated2DAssets");
        }
    }

    private static PhysicsMaterial2D GetOrCreatePhysicsMaterial(string name, float bounciness, float friction)
    {
        string path = $"{AssetFolder}/{name}.physicsMaterial2D";
        PhysicsMaterial2D mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
        if (mat == null)
        {
            mat = new PhysicsMaterial2D(name);
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.bounciness = bounciness;
        mat.friction = friction;
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        return mat;
    }

    private static Sprite GetOrCreateSquareSprite()
    {
        string path = $"{AssetFolder}/SquareSprite.png";
        if (!File.Exists(path))
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
        }

        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null && importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 64f;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Sprite GetOrCreateCircleSprite()
    {
        string path = $"{AssetFolder}/CircleSprite.png";
        if (!File.Exists(path))
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float radius = size * 0.5f;
            float rSq = radius * radius;
            Vector2 center = new Vector2(radius - 0.5f, radius - 0.5f);

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center.x;
                    float dy = y - center.y;
                    pixels[y * size + x] = (dx * dx + dy * dy <= rSq) ? Color.white : Color.clear;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
        }

        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null && importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 64f;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
