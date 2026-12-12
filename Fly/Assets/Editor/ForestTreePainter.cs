using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public sealed class ForestTreePainter : EditorWindow
{
    private const string PaintedGroupName = "Forest - Painted Trees";
    private const string ExistingGroupName = "Forest - Added Trees";
    private readonly System.Random random = new System.Random();
    private readonly List<GameObject> prefabs = new List<GameObject>();
    private Terrain terrain;
    private bool brushEnabled;
    private bool erase;
    private float radius = 28f;
    private int treesPerStamp = 6;
    private float minimumSpacing = 9f;
    private float minimumScale = 0.85f;
    private float maximumScale = 1.2f;
    private float maximumSlope = 30f;
    private Vector3 lastStamp;
    private bool hasLastStamp;

    [MenuItem("Tools/Forest/Tree Painter")]
    public static void Open()
    {
        GetWindow<ForestTreePainter>("Tree Painter");
    }

    private void OnEnable()
    {
        SceneView.duringSceneGui += DrawBrush;
        if (terrain == null) terrain = FindAnyObjectByType<Terrain>();
        if (prefabs.Count == 0)
        {
            AddPrefab("Assets/Art/ForestTrees/PineTree01/Tall Pine A.prefab");
            AddPrefab("Assets/Realistic Tree/Prefabs/URP/Spruce/Spruce 2.prefab");
            AddPrefab("Assets/Realistic Tree/Prefabs/URP/Spruce/Spruce 4.prefab");
            AddPrefab("Assets/Realistic Tree/Prefabs/URP/Spruce/Spruce 6.prefab");
        }
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= DrawBrush;
    }

    private void AddPrefab(string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab != null) prefabs.Add(prefab);
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox("Paints editable tree prefab instances on the terrain. It does not change terrain heights, textures, or existing trees.", MessageType.Info);
        terrain = (Terrain)EditorGUILayout.ObjectField("Ground Terrain", terrain, typeof(Terrain), true);
        brushEnabled = EditorGUILayout.ToggleLeft("Enable Scene brush", brushEnabled);
        erase = EditorGUILayout.ToggleLeft("Erase painted trees", erase);
        radius = EditorGUILayout.Slider("Brush radius (m)", radius, 3f, 80f);
        if (!erase)
        {
            treesPerStamp = EditorGUILayout.IntSlider("Trees per stroke", treesPerStamp, 1, 25);
            minimumSpacing = EditorGUILayout.Slider("Minimum spacing (m)", minimumSpacing, 1f, 30f);
            minimumScale = EditorGUILayout.Slider("Minimum scale", minimumScale, 0.4f, 3f);
            maximumScale = EditorGUILayout.Slider("Maximum scale", maximumScale, minimumScale, 4f);
            maximumSlope = EditorGUILayout.Slider("Maximum slope", maximumSlope, 0f, 60f);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Tree prefabs to mix", EditorStyles.boldLabel);
            for (int i = 0; i < prefabs.Count; i++)
            {
                EditorGUILayout.BeginHorizontal();
                prefabs[i] = (GameObject)EditorGUILayout.ObjectField(prefabs[i], typeof(GameObject), false);
                if (GUILayout.Button("Remove", GUILayout.Width(65)))
                {
                    prefabs.RemoveAt(i);
                    i--;
                }
                EditorGUILayout.EndHorizontal();
            }
            if (GUILayout.Button("Add tree slot")) prefabs.Add(null);
            if (Selection.activeGameObject != null && PrefabUtility.GetCorrespondingObjectFromSource(Selection.activeGameObject) != null &&
                GUILayout.Button("Add selected tree prefab"))
            {
                var selectedPrefab = PrefabUtility.GetCorrespondingObjectFromSource(Selection.activeGameObject);
                if (!prefabs.Contains(selectedPrefab)) prefabs.Add(selectedPrefab);
            }
        }
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("Left-click or drag in Scene view. Alt orbits normally. Ctrl+Z undoes a stroke. Erase only removes trees from Forest - Painted Trees.", MessageType.None);
    }

    private void DrawBrush(SceneView view)
    {
        if (!brushEnabled || terrain == null || terrain.terrainData == null) return;
        var e = Event.current;
        if (e.type == EventType.MouseUp) hasLastStamp = false;
        var collider = terrain.GetComponent<TerrainCollider>();
        if (collider == null || !collider.Raycast(HandleUtility.GUIPointToWorldRay(e.mousePosition), out var hit, 10000f)) return;
        Handles.color = erase ? new Color(1f, 0.35f, 0.25f, 0.9f) : new Color(0.5f, 1f, 0.5f, 0.9f);
        Handles.DrawWireDisc(hit.point, hit.normal, radius);
        if (e.type == EventType.Layout && !e.alt)
            HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
        if (e.button != 0 || e.alt || (e.type != EventType.MouseDown && e.type != EventType.MouseDrag)) return;
        if (e.type == EventType.MouseDrag && hasLastStamp && Vector3.Distance(hit.point, lastStamp) < radius * 0.5f) return;

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(erase ? "Erase painted trees" : "Paint trees");
        if (erase) Erase(hit.point);
        else Paint(hit.point);
        Undo.CollapseUndoOperations(undoGroup);
        lastStamp = hit.point;
        hasLastStamp = true;
        e.Use();
    }

    private void Paint(Vector3 center)
    {
        var choices = prefabs.FindAll(p => p != null && PrefabUtility.IsPartOfPrefabAsset(p));
        if (choices.Count == 0) return;
        var painted = GetOrCreatePaintedGroup();
        var data = terrain.terrainData;
        var origin = terrain.transform.position;
        var occupied = new List<Vector2>();
        AddPositions(occupied, painted);
        var existing = FindGroup(ExistingGroupName);
        if (existing != null) AddPositions(occupied, existing);
        float spacingSquared = minimumSpacing * minimumSpacing;
        int placed = 0;
        for (int attempt = 0; attempt < treesPerStamp * 12 && placed < treesPerStamp; attempt++)
        {
            float angle = (float)(random.NextDouble() * Math.PI * 2);
            float distance = radius * Mathf.Sqrt((float)random.NextDouble());
            float x = center.x + Mathf.Cos(angle) * distance;
            float z = center.z + Mathf.Sin(angle) * distance;
            float nx = (x - origin.x) / data.size.x;
            float nz = (z - origin.z) / data.size.z;
            if (nx < 0f || nx > 1f || nz < 0f || nz > 1f || data.GetSteepness(nx, nz) > maximumSlope) continue;
            var point = new Vector2(x, z);
            if (occupied.Exists(p => (p - point).sqrMagnitude < spacingSquared)) continue;

            var prefab = choices[random.Next(choices.Count)];
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, terrain.gameObject.scene);
            Undo.RegisterCreatedObjectUndo(instance, "Paint tree");
            instance.transform.SetParent(painted.transform, true);
            instance.transform.position = new Vector3(x, terrain.SampleHeight(new Vector3(x, 0f, z)) + origin.y, z);
            instance.transform.rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
            instance.transform.localScale = Vector3.one * Mathf.Lerp(minimumScale, maximumScale, (float)random.NextDouble());
            occupied.Add(point);
            placed++;
        }
    }

    private void Erase(Vector3 center)
    {
        var group = FindGroup(PaintedGroupName);
        if (group == null) return;
        float radiusSquared = radius * radius;
        for (int i = group.transform.childCount - 1; i >= 0; i--)
        {
            var child = group.transform.GetChild(i);
            float dx = child.position.x - center.x;
            float dz = child.position.z - center.z;
            if (dx * dx + dz * dz <= radiusSquared) Undo.DestroyObjectImmediate(child.gameObject);
        }
    }

    private static void AddPositions(List<Vector2> positions, GameObject group)
    {
        foreach (Transform child in group.transform)
            positions.Add(new Vector2(child.position.x, child.position.z));
    }

    private GameObject FindGroup(string name)
    {
        var scene = terrain.gameObject.scene;
        foreach (var root in scene.GetRootGameObjects())
            if (root.name == name) return root;
        return null;
    }

    private GameObject GetOrCreatePaintedGroup()
    {
        var group = FindGroup(PaintedGroupName);
        if (group != null) return group;
        group = new GameObject(PaintedGroupName);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(group, terrain.gameObject.scene);
        Undo.RegisterCreatedObjectUndo(group, "Create painted trees group");
        return group;
    }
}
