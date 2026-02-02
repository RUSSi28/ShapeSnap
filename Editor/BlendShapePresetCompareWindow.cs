using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public class BlendShapePresetCompareWindow : EditorWindow
{
    private SkinnedMeshRenderer targetRenderer;
    private List<BlendShapeSnapshot> snapshots = new();
    private Vector2 presetScroll;
    private Vector2 sliderScroll;

    private Vector2 blendShapeScroll;

    [System.Serializable]
    private class BlendShapeSnapshot
    {
        public string name;
        public Dictionary<int, float> weights;
        public Texture2D preview;
    }

    [MenuItem("Tools/ShapeSnap")]
    public static void OpenWindow()
    {
        GetWindow<BlendShapePresetCompareWindow>("BlendShape Compare");
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("", EditorStyles.boldLabel);

        targetRenderer = (SkinnedMeshRenderer)EditorGUILayout.ObjectField(
            "SkinnedMeshRenderer",
            targetRenderer,
            typeof(SkinnedMeshRenderer),
            true
        );

        if (targetRenderer == null)
        {
            EditorGUILayout.HelpBox("SkinnedMeshRenderer を指定してください", MessageType.Info);
            return;
        }

        EditorGUILayout.Space();

        if (GUILayout.Button("Capture SceneView + Save BlendShape", GUILayout.Height(50)))
        {
            SaveSnapshot();
        }

        EditorGUILayout.Space();
        DrawSnapshotsHorizontal();

        EditorGUILayout.Space();
        DrawBlendShapeSliders();
    }

    void SaveSnapshot()
    {
        Mesh mesh = targetRenderer.sharedMesh;
        if (mesh == null) return;

        var snapshot = new BlendShapeSnapshot
        {
            name = $"Snapshot {snapshots.Count + 1}",
            weights = new Dictionary<int, float>(),
            preview = CaptureSceneView()
        };

        for (int i = 0; i < mesh.blendShapeCount; i++)
        {
            snapshot.weights[i] = targetRenderer.GetBlendShapeWeight(i);
        }

        snapshots.Add(snapshot);
    }

    void DrawSnapshotsHorizontal()
    {
        if (snapshots.Count == 0) return;

        EditorGUILayout.LabelField("Saved Presets", EditorStyles.boldLabel);

        presetScroll = EditorGUILayout.BeginScrollView(
            presetScroll,
            false,
            true,
            GUILayout.Height(300)
        );

        EditorGUILayout.BeginHorizontal();

        for (int i = 0; i < snapshots.Count; i++)
        {
            var snap = snapshots[i];

            EditorGUILayout.BeginVertical("box", GUILayout.Width(220));

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(snap.name, EditorStyles.boldLabel);
            if (GUILayout.Button("✕", GUILayout.Width(20)))
            {
                snapshots.RemoveAt(i);
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
                break;
            }
            EditorGUILayout.EndHorizontal();

            if (snap.preview != null)
            {
                GUILayout.Label(snap.preview, GUILayout.Width(200), GUILayout.Height(200));
            }

            if (GUILayout.Button("Apply", GUILayout.Height(50)))
            {
                ApplySnapshot(snap);
            }

            EditorGUILayout.EndVertical();
        }

        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndScrollView();
    }

    void DrawBlendShapeSliders()
    {
        if (targetRenderer == null)
            return;

        Mesh mesh = targetRenderer.sharedMesh;
        if (mesh == null)
        {
            EditorGUILayout.HelpBox("No mesh found", MessageType.Warning);
            return;
        }

        EditorGUILayout.LabelField("BlendShape Sliders", EditorStyles.boldLabel);

        blendShapeScroll = EditorGUILayout.BeginScrollView(
            blendShapeScroll,
            GUILayout.ExpandHeight(true)
        );

        int count = mesh.blendShapeCount;

        for (int i = 0; i < count; i++)
        {
            string name = mesh.GetBlendShapeName(i);
            float value = targetRenderer.GetBlendShapeWeight(i);

            float newValue = EditorGUILayout.Slider(name, value, 0f, 100f);

            if (!Mathf.Approximately(value, newValue))
            {
                targetRenderer.SetBlendShapeWeight(i, newValue);
                SceneView.RepaintAll();
            }
        }

        EditorGUILayout.EndScrollView();
    }
    void ApplySnapshot(BlendShapeSnapshot snapshot)
    {
        foreach (var kv in snapshot.weights)
        {
            targetRenderer.SetBlendShapeWeight(kv.Key, kv.Value);
        }
        SceneView.RepaintAll();
    }

    Texture2D CaptureSceneView()
    {
        SceneView view = SceneView.lastActiveSceneView;
        if (view == null || view.camera == null) return null;

        Camera cam = view.camera;

        int size = 512;
        RenderTexture rt = new RenderTexture(size, size, 24);
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
        tex.Apply();

        cam.targetTexture = null;
        RenderTexture.active = null;
        rt.Release();

        return tex;
    }
}
