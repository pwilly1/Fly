using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public sealed class ForestVegetationPainter : EditorWindow
{
    private const string PrefabFolder = "Assets/Art/ForestVegetation/Prefabs/";
    private const string PaintedGroupName = "Forest - Painted Vegetation";

    private readonly string[][] plantNames =
    {
        new[] { "fern_02_a", "fern_02_b", "fern_02_c", "fern_02_d" },
        new[] { "shrub_03_a_LOD0", "shrub_03_b_LOD0", "shrub_03_c_LOD0" },
        new[] { "weed_plant_02_a_LOD0", "weed_plant_02_b_LOD0", "shrub_sorrel_01_a" },
        new[] { "grass_bermuda_01_medium_a", "grass_bermuda_01_medium_c", "grass_bermuda_01_seedling_a" }
    };

    private Terrain terrain;
    private bool brushEnabled;
    private bool erase;
    private bool[] categories = { true, true, true, true };
    private float radius = 8f;
    private int plantsPerStamp = 12;
    private float minScale = 0.8f;
    private float maxScale = 1.6f;
    private float maxSlope = 32f;
    private Vector3 lastStamp;
    private bool hasLastStamp;
    private readonly System.Random random = new System.Random();

    [MenuItem("Tools/Forest/Vegetation Painter")]
    public static void Open()
    {
        GetWindow<ForestVegetationPainter>("Vegetation Painter");
    }

    private void OnEnable()
    {
        SceneView.duringSceneGui += DrawSceneBrush;
        if (terrain == null) terrain = UnityEngine.Object.FindAnyObjectByType<Terrain>();
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= DrawSceneBrush;
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox("Paints editable plant prefab instances. Terrain heights and textures are not changed.", MessageType.Info);
        terrain = (Terrain)EditorGUILayout.ObjectField("Ground Terrain", terrain, typeof(Terrain), true);
        brushEnabled = EditorGUILayout.ToggleLeft("Enable Scene brush", brushEnabled);
        erase = EditorGUILayout.ToggleLeft("Erase painted plants", erase);
        radius = EditorGUILayout.Slider("Brush radius (m)", radius, 1f, 30f);
        if (!erase)
        {
            plantsPerStamp = EditorGUILayout.IntSlider("Plants per stroke", plantsPerStamp, 1, 40);
            minScale = EditorGUILayout.Slider("Minimum scale", minScale, 0.3f, 4f);
            maxScale = EditorGUILayout.Slider("Maximum scale", maxScale, minScale, 5f);
            maxSlope = EditorGUILayout.Slider("Maximum slope", maxSlope, 0f, 60f);
            EditorGUILayout.LabelField("Plant types", EditorStyles.boldLabel);
            categories[0] = EditorGUILayout.ToggleLeft("Ferns", categories[0]);
            categories[1] = EditorGUILayout.ToggleLeft("Shrubs", categories[1]);
            categories[2] = EditorGUILayout.ToggleLeft("Low plants", categories[2]);
            categories[3] = EditorGUILayout.ToggleLeft("Grass tufts", categories[3]);
        }
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("In Scene view, left-click or drag to paint. Hold Alt to orbit normally. Use Ctrl+Z to undo a stroke. Erase affects only Forest - Painted Vegetation.", MessageType.None);
    }

    private void DrawSceneBrush(SceneView view)
    {
        if (!brushEnabled || terrain == null || !terrain.gameObject.scene.IsValid()) return;
        var e = Event.current;
        var ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
        var terrainCollider = terrain.GetComponent<TerrainCollider>();
        if (terrainCollider == null || !terrainCollider.Raycast(ray, out var hit, 10000f)) return;

        Handles.color = erase ? new Color(1f, 0.35f, 0.25f, 0.9f) : new Color(0.55f, 1f, 0.55f, 0.9f);
        Handles.DrawWireDisc(hit.point, hit.normal, radius);
        view.Repaint();

        if (e.type == EventType.Layout && !e.alt)
            HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
        if (e.button != 0 || e.alt) return;
        if (e.type == EventType.MouseUp)
        {
            hasLastStamp = false;
            return;
        }
        if (e.type != EventType.MouseDown && e.type != EventType.MouseDrag) return;
        if (e.type == EventType.MouseDrag && hasLastStamp &&
            Vector3.Distance(hit.point, lastStamp) < radius * 0.45f) return;

        if (e.type == EventType.MouseDown)
        {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(erase ? "Erase forest vegetation" : "Paint forest vegetation");
        }
        if (erase) Erase(hit.point);
        else Paint(hit.point);
        lastStamp = hit.point;
        hasLastStamp = true;
        e.Use();
    }

    private void Paint(Vector3 center)
    {
        var choices = new List<string>();
        for (int i = 0; i < categories.Length; i++)
            if (categories[i]) choices.AddRange(plantNames[i]);
        if (choices.Count == 0) return;

        var group = GetOrCreateGroup();
        var data = terrain.terrainData;
        var origin = terrain.transform.position;
        for (int n = 0; n < plantsPerStamp; n++)
        {
            float angle = (float)(random.NextDouble() * Math.PI * 2);
            float distance = radius * Mathf.Sqrt((float)random.NextDouble());
            float x = center.x + Mathf.Cos(angle) * distance;
            float z = center.z + Mathf.Sin(angle) * distance;
            float nx = (x - origin.x) / data.size.x;
            float nz = (z - origin.z) / data.size.z;
            if (nx < 0 || nx > 1 || nz < 0 || nz > 1 ||
                data.GetSteepness(nx, nz) > maxSlope) continue;

            string name = choices[random.Next(choices.Count)];
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + name + ".prefab");
            if (prefab == null) continue;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, terrain.gameObject.scene);
            Undo.RegisterCreatedObjectUndo(instance, "Paint forest vegetation");
            instance.transform.SetParent(group.transform, true);
            float y = terrain.SampleHeight(new Vector3(x, 0, z)) + origin.y;
            instance.transform.position = new Vector3(x, y + 0.02f, z);
            instance.transform.rotation = Quaternion.Euler(0, (float)random.NextDouble() * 360f, 0);
            float scale = Mathf.Lerp(minScale, maxScale, (float)random.NextDouble());
            instance.transform.localScale = Vector3.one * scale;
        }
    }

    private void Erase(Vector3 center)
    {
        var group = GameObject.Find(PaintedGroupName);
        if (group == null || group.scene != terrain.gameObject.scene) return;
        float squareRadius = radius * radius;
        for (int i = group.transform.childCount - 1; i >= 0; i--)
        {
            var child = group.transform.GetChild(i);
            float dx = child.position.x - center.x;
            float dz = child.position.z - center.z;
            if (dx * dx + dz * dz <= squareRadius)
                Undo.DestroyObjectImmediate(child.gameObject);
        }
    }

    private GameObject GetOrCreateGroup()
    {
        var group = GameObject.Find(PaintedGroupName);
        if (group != null && group.scene == terrain.gameObject.scene) return group;
        group = new GameObject(PaintedGroupName);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(group, terrain.gameObject.scene);
        Undo.RegisterCreatedObjectUndo(group, "Create painted vegetation group");
        return group;
    }
}
