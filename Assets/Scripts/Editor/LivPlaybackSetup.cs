#if UNITY_EDITOR
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

public static class LivPlaybackSetup
{
    private const string GroundLayerName = "Ground";

    [MenuItem("Tools/Liv/Fix Playback Jitter")]
    public static void FixPlaybackJitter()
    {
        var liv = GameObject.Find("Liv");
        var ground = GameObject.Find("Ground");
        var camera = GameObject.Find("Main Camera");

        if (liv == null)
        {
            Debug.LogError("Liv object not found in scene.");
            return;
        }

        EnsureLayer(GroundLayerName);
        var groundLayer = LayerMask.GetMask(GroundLayerName);

        if (ground != null)
        {
            ground.layer = LayerMask.NameToLayer(GroundLayerName);
        }

        var visual = EnsureVisualChild(liv);
        EnsureComponent<LivVisualSnap>(visual, snap =>
        {
            var so = new SerializedObject(snap);
            so.FindProperty("physicsRoot").objectReferenceValue = liv.transform;
            so.FindProperty("pixelsPerUnit").floatValue = 100f;
            so.ApplyModifiedPropertiesWithoutUndo();
        });

        if (camera != null)
        {
            foreach (var component in camera.GetComponents<Component>())
            {
                if (component != null && component.GetType().Name == "CameraFollow2D")
                {
                    Object.DestroyImmediate(component);
                }
            }

            camera.transform.SetParent(liv.transform, false);
            camera.transform.localPosition = new Vector3(0f, 0.35f, -10f);
            camera.transform.localRotation = Quaternion.identity;
        }

        var animator = visual.GetComponent<Animator>();
        var spriteRenderer = visual.GetComponent<SpriteRenderer>();
        var livAnimatorController = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(
            "Assets/Art/Characters/Liv/Animator/Liv.controller");
        if (animator != null && livAnimatorController != null)
        {
            animator.runtimeAnimatorController = livAnimatorController;
            EditorUtility.SetDirty(animator);
        }

        var controller = liv.GetComponent<LivController2D>();
        if (controller != null)
        {
            var so = new SerializedObject(controller);
            so.FindProperty("groundLayer").intValue = groundLayer;
            so.FindProperty("groundCheckRadius").floatValue = 0.05f;
            so.FindProperty("animator").objectReferenceValue = animator;
            so.FindProperty("spriteRenderer").objectReferenceValue = spriteRenderer;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        var rb = liv.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.useFullKinematicContacts = true;
            rb.interpolation = RigidbodyInterpolation2D.None;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        EditorUtility.SetDirty(liv);
        if (camera != null) EditorUtility.SetDirty(camera);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        Debug.Log("Liv playback jitter fix applied.");
    }

    private static GameObject EnsureVisualChild(GameObject liv)
    {
        var visualTransform = liv.transform.Find("Visual");
        var visual = visualTransform != null ? visualTransform.gameObject : new GameObject("Visual");
        visual.transform.SetParent(liv.transform, false);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = Vector3.one;

        MoveComponent<SpriteRenderer>(liv, visual);
        MoveComponent<Animator>(liv, visual);

        return visual;
    }

    private static void MoveComponent<T>(GameObject from, GameObject to) where T : Component
    {
        var source = from.GetComponent<T>();
        if (source == null || to.GetComponent<T>() != null)
        {
            return;
        }

        ComponentUtility.CopyComponent(source);
        ComponentUtility.PasteComponentAsNew(to);
        Object.DestroyImmediate(source, true);
    }

    private static void EnsureLayer(string layerName)
    {
        if (LayerMask.NameToLayer(layerName) >= 0)
        {
            return;
        }

        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tagManager.FindProperty("layers");

        for (var i = 8; i < layers.arraySize; i++)
        {
            var layer = layers.GetArrayElementAtIndex(i);
            if (!string.IsNullOrEmpty(layer.stringValue))
            {
                continue;
            }

            layer.stringValue = layerName;
            tagManager.ApplyModifiedProperties();
            return;
        }

        Debug.LogWarning("No empty user layer slot available for Ground.");
    }

    private static T EnsureComponent<T>(GameObject target, System.Action<T> configure = null) where T : Component
    {
        var component = target.GetComponent<T>();
        if (component == null)
        {
            component = target.AddComponent<T>();
        }

        configure?.Invoke(component);
        return component;
    }
}
#endif
