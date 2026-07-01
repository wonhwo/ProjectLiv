#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class LivTestArenaSetup
{
    private const string ArenaRootName = "TestArena";
    private const string SpriteDir = "Assets/Art/TestArena/Sprites";
    private const float GroundWidth = 120f;
    private const float GroundHeight = 1.25f;
    private const float GroundY = -1.5f;
    private const float MarkerSpacing = 5f;

    [MenuItem("Tools/Liv/Build Test Arena")]
    public static void BuildTestArena()
    {
        EnsureSprites();

        var white = LoadSprite("White.png");
        var grass = LoadSprite("Grass.png");
        var dirt = LoadSprite("Dirt.png");
        var post = LoadSprite("Post.png");
        var rock = LoadSprite("Rock.png");
        var bush = LoadSprite("Bush.png");
        var hill = LoadSprite("Hill.png");
        var sky = LoadSprite("SkyBand.png");

        var arena = GetOrCreate(ArenaRootName);
        var background = GetOrCreateChild(arena, "Background");
        var markers = GetOrCreateChild(arena, "Markers");
        var props = GetOrCreateChild(arena, "Props");

        ClearChildren(background);
        ClearChildren(markers);
        ClearChildren(props);

        ConfigureGround(grass, dirt, white);
        BuildBackground(background, sky, hill, white);
        BuildMarkers(markers, post, white);
        BuildProps(props, rock, bush, white);
        PlaceLivNearCenter();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("[Liv] Test arena built — wide floor + distance markers + props.");
    }

    private static void ConfigureGround(Sprite grass, Sprite dirt, Sprite white)
    {
        var ground = GameObject.Find("Ground");
        if (ground == null)
        {
            ground = new GameObject("Ground");
        }

        ground.layer = LayerMask.NameToLayer("Ground");
        if (ground.layer < 0)
        {
            ground.layer = 8;
        }

        ground.transform.position = new Vector3(0f, GroundY, 0f);
        ground.transform.rotation = Quaternion.identity;
        ground.transform.localScale = Vector3.one;

        var renderer = GetOrAdd<SpriteRenderer>(ground);
        renderer.sprite = grass;
        renderer.drawMode = SpriteDrawMode.Tiled;
        renderer.size = new Vector2(GroundWidth, GroundHeight);
        renderer.color = Color.white;
        renderer.sortingOrder = 0;

        var collider = GetOrAdd<BoxCollider2D>(ground);
        collider.offset = Vector2.zero;
        collider.size = new Vector2(GroundWidth, GroundHeight);

        var half = GroundWidth * 0.5f;
        var stripeWidth = 4f;
        var stripeRoot = GameObject.Find("GroundStripes");
        if (stripeRoot == null)
        {
            stripeRoot = new GameObject("GroundStripes");
        }

        stripeRoot.transform.position = Vector3.zero;
        ClearChildren(stripeRoot);

        for (var x = -half; x < half; x += stripeWidth * 2f)
        {
            var stripe = CreateSpriteObject(
                "Stripe",
                dirt,
                new Vector3(x + stripeWidth * 0.5f, GroundY + 0.02f, 0f),
                new Vector2(stripeWidth, GroundHeight * 0.35f),
                new Color(1f, 1f, 1f, 0.55f),
                1);
            stripe.transform.SetParent(stripeRoot.transform, true);
        }

        var edgeLeft = CreateSpriteObject(
            "EdgeLeft",
            white,
            new Vector3(-half + 0.15f, GroundY, 0f),
            new Vector2(0.3f, GroundHeight + 0.2f),
            new Color(0.25f, 0.22f, 0.2f, 1f),
            2);
        edgeLeft.transform.SetParent(stripeRoot.transform, true);

        var edgeRight = CreateSpriteObject(
            "EdgeRight",
            white,
            new Vector3(half - 0.15f, GroundY, 0f),
            new Vector2(0.3f, GroundHeight + 0.2f),
            new Color(0.25f, 0.22f, 0.2f, 1f),
            2);
        edgeRight.transform.SetParent(stripeRoot.transform, true);

        var arena = GameObject.Find(ArenaRootName);
        if (arena != null)
        {
            stripeRoot.transform.SetParent(arena.transform, true);
        }

        WidenCamera();
    }

    private static void WidenCamera()
    {
        var camera = GameObject.Find("Main Camera");
        if (camera == null)
        {
            return;
        }

        var cam = camera.GetComponent<Camera>();
        if (cam != null && cam.orthographic)
        {
            cam.orthographicSize = 2.8f;
        }
    }

    private static void BuildBackground(GameObject parent, Sprite sky, Sprite hill, Sprite white)
    {
        var skyBand = CreateSpriteObject(
            "SkyBand",
            sky,
            new Vector3(0f, 1.8f, 0f),
            new Vector2(GroundWidth + 20f, 3.5f),
            new Color(0.45f, 0.62f, 0.82f, 1f),
            -20);
        skyBand.transform.SetParent(parent.transform, true);

        var hillPositions = new[]
        {
            new Vector3(-42f, -0.55f, 0f),
            new Vector3(-18f, -0.75f, 0f),
            new Vector3(8f, -0.65f, 0f),
            new Vector3(34f, -0.8f, 0f),
            new Vector3(52f, -0.6f, 0f)
        };

        var hillColors = new[]
        {
            new Color(0.28f, 0.42f, 0.34f, 1f),
            new Color(0.24f, 0.38f, 0.31f, 1f),
            new Color(0.3f, 0.45f, 0.36f, 1f),
            new Color(0.22f, 0.35f, 0.29f, 1f),
            new Color(0.27f, 0.4f, 0.33f, 1f)
        };

        for (var i = 0; i < hillPositions.Length; i++)
        {
            var hillObj = CreateSpriteObject(
                $"Hill_{i + 1}",
                hill,
                hillPositions[i],
                new Vector2(16f + i * 1.5f, 5f + i * 0.2f),
                hillColors[i],
                -10 - i);
            hillObj.transform.SetParent(parent.transform, true);
        }

        var cloud = CreateSpriteObject(
            "CloudStrip",
            white,
            new Vector3(0f, 2.2f, 0f),
            new Vector2(GroundWidth, 0.35f),
            new Color(1f, 1f, 1f, 0.08f),
            -15);
        cloud.transform.SetParent(parent.transform, true);
    }

    private static void BuildMarkers(GameObject parent, Sprite post, Sprite white)
    {
        var half = GroundWidth * 0.5f - 1f;
        var index = 0;

        for (var x = -half; x <= half; x += MarkerSpacing)
        {
            var height = 1.1f + (index % 3) * 0.25f;
            var hue = Mathf.Repeat(index * 0.11f, 1f);
            var postColor = Color.HSVToRGB(hue, 0.45f, 0.95f);

            var marker = CreateSpriteObject(
                $"Marker_{index:00}",
                post,
                new Vector3(x, GroundY + GroundHeight * 0.5f + height * 0.5f, 0f),
                new Vector2(0.22f, height),
                postColor,
                5);
            marker.transform.SetParent(parent.transform, true);

            var cap = CreateSpriteObject(
                $"MarkerCap_{index:00}",
                white,
                new Vector3(x, GroundY + GroundHeight * 0.5f + height + 0.12f, 0f),
                new Vector2(0.38f, 0.14f),
                postColor * 1.1f,
                6);
            cap.transform.SetParent(marker.transform, true);

            index++;
        }
    }

    private static void BuildProps(GameObject parent, Sprite rock, Sprite bush, Sprite white)
    {
        var placements = new (float x, string type, float yOffset, Vector2 size, Color color, int order)[]
        {
            (-48f, "rock", 0.15f, new Vector2(0.9f, 0.55f), new Color(0.45f, 0.43f, 0.4f, 1f), 3),
            (-33f, "bush", 0.2f, new Vector2(1.1f, 0.75f), new Color(0.2f, 0.55f, 0.28f, 1f), 3),
            (-12f, "rock", 0.12f, new Vector2(0.7f, 0.45f), new Color(0.5f, 0.47f, 0.42f, 1f), 3),
            (6f, "bush", 0.18f, new Vector2(1.3f, 0.85f), new Color(0.18f, 0.5f, 0.26f, 1f), 3),
            (22f, "rock", 0.1f, new Vector2(1.05f, 0.62f), new Color(0.42f, 0.4f, 0.38f, 1f), 3),
            (41f, "bush", 0.16f, new Vector2(1.15f, 0.8f), new Color(0.22f, 0.52f, 0.3f, 1f), 3),
            (58f, "rock", 0.14f, new Vector2(0.85f, 0.5f), new Color(0.48f, 0.45f, 0.4f, 1f), 3)
        };

        foreach (var (x, type, yOffset, size, color, order) in placements)
        {
            var sprite = type == "bush" ? bush : rock;
            var prop = CreateSpriteObject(
                $"{type}_{x:0}",
                sprite,
                new Vector3(x, GroundY + GroundHeight * 0.5f + yOffset, 0f),
                size,
                color,
                order);
            prop.transform.SetParent(parent.transform, true);
        }

        var crate = CreateSpriteObject(
            "Crate",
            white,
            new Vector3(-4f, GroundY + 0.55f, 0f),
            new Vector2(0.75f, 0.75f),
            new Color(0.62f, 0.45f, 0.28f, 1f),
            4);
        crate.transform.SetParent(parent.transform, true);
    }

    private static void PlaceLivNearCenter()
    {
        var liv = GameObject.Find("Liv");
        if (liv == null)
        {
            return;
        }

        liv.transform.position = new Vector3(-8f, 0f, 0f);
    }

    private static GameObject CreateSpriteObject(
        string name,
        Sprite sprite,
        Vector3 position,
        Vector2 size,
        Color color,
        int sortingOrder)
    {
        var go = new GameObject(name);
        go.transform.position = position;
        go.transform.localScale = Vector3.one;

        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.drawMode = SpriteDrawMode.Sliced;
        renderer.size = size;
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;
        return go;
    }

    private static void EnsureSprites()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Art"))
        {
            AssetDatabase.CreateFolder("Assets", "Art");
        }

        if (!AssetDatabase.IsValidFolder("Assets/Art/TestArena"))
        {
            AssetDatabase.CreateFolder("Assets/Art", "TestArena");
        }

        if (!AssetDatabase.IsValidFolder(SpriteDir))
        {
            AssetDatabase.CreateFolder("Assets/Art/TestArena", "Sprites");
        }

        SaveColorSprite("White.png", Color.white);
        SaveColorSprite("Grass.png", new Color(0.34f, 0.62f, 0.34f, 1f));
        SaveColorSprite("Dirt.png", new Color(0.55f, 0.4f, 0.28f, 1f));
        SaveColorSprite("Post.png", new Color(0.85f, 0.85f, 0.85f, 1f));
        SaveColorSprite("Rock.png", new Color(0.55f, 0.52f, 0.48f, 1f));
        SaveColorSprite("Bush.png", new Color(0.22f, 0.58f, 0.3f, 1f));
        SaveColorSprite("Hill.png", new Color(0.3f, 0.46f, 0.36f, 1f));
        SaveColorSprite("SkyBand.png", new Color(0.5f, 0.68f, 0.88f, 1f));

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static void SaveColorSprite(string fileName, Color color)
    {
        var path = $"{SpriteDir}/{fileName}";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) != null)
        {
            return;
        }

        var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        var pixels = new Color[16];
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = color;
        }

        texture.SetPixels(pixels);
        texture.Apply();

        System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(path);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 4;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
    }

    private static Sprite LoadSprite(string fileName)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteDir}/{fileName}");
    }

    private static GameObject GetOrCreate(string name)
    {
        var existing = GameObject.Find(name);
        if (existing != null)
        {
            return existing;
        }

        return new GameObject(name);
    }

    private static GameObject GetOrCreateChild(GameObject parent, string childName)
    {
        var childTransform = parent.transform.Find(childName);
        if (childTransform != null)
        {
            return childTransform.gameObject;
        }

        var child = new GameObject(childName);
        child.transform.SetParent(parent.transform, false);
        return child;
    }

    private static void ClearChildren(GameObject parent)
    {
        if (parent == null)
        {
            return;
        }

        for (var i = parent.transform.childCount - 1; i >= 0; i--)
        {
            Object.DestroyImmediate(parent.transform.GetChild(i).gameObject);
        }
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        var component = go.GetComponent<T>();
        if (component == null)
        {
            component = go.AddComponent<T>();
        }

        return component;
    }
}
#endif
