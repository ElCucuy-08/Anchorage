using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Finishes the prison interior: builds the missing 2nd floor, adds a third
/// floor above the hall, installs proper staircases and lights.
/// Runs once automatically when the map_indor scene is open (after a script
/// reload) and can also be re-run from Tools/Prison/Finish Floors.
/// </summary>
[InitializeOnLoad]
public static class PrisonFinisher
{
    const string ScenePath = "Assets/Scene/map_indor.unity";
    const string PrefKey = "Anchorage.PrisonFinisher.v9";
    const string RootName = "GEN_PrisonFloors";

    // Storey levels (world Y).
    const float L1 = 0f;
    const float L2 = 2.13f;   // 1st floor ceiling / 2nd floor
    const float L3 = 4.34f;   // 2nd floor ceiling / 3rd floor
    const float L4 = 6.55f;   // 3rd floor roof
    const float T = 0.2f;     // wall thickness

    static Material _wall;
    static Material _floor;
    static Material _ceiling;
    static Material _metal;
    static Material _window;

    static PrisonFinisher()
    {
        EditorApplication.delayCall += AutoRun;
    }

    [MenuItem("Tools/Prison/Finish Floors (2nd + 3rd)")]
    public static void BuildFromMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Prison Finisher", "Exit Play mode first.", "OK");
            return;
        }

        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        Build();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorUtility.DisplayDialog("Prison Finisher", "2nd and 3rd floors rebuilt.", "OK");
    }

    static void AutoRun()
    {
        if (EditorPrefs.GetBool(PrefKey, false)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += AutoRun;
            return;
        }

        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) return;

        try
        {
            Build();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EditorPrefs.SetBool(PrefKey, true);
            Debug.Log("[PrisonFinisher] 2nd and 3rd floors built, scene saved.");
        }
        catch (Exception e)
        {
            Debug.LogError("[PrisonFinisher] Failed: " + e);
        }
    }

    // ------------------------------------------------------------------ build

    static void Build()
    {
        Backup();
        LoadMaterials();

        var existingRoot = GameObject.Find(RootName);
        if (existingRoot != null) UnityEngine.Object.DestroyImmediate(existingRoot);

        var oldStairs = FindByName("STUPENKI");
        if (oldStairs != null) UnityEngine.Object.DestroyImmediate(oldStairs);

        CutHallCeilingForStairwell();
        CutSecondFloorForStairwell();

        FixPlayerController();

        var root = new GameObject(RootName).transform;
        root.position = Vector3.zero;
        root.rotation = Quaternion.identity;
        root.localScale = Vector3.one;

        BuildSecondFloor(root);
        BuildStairToSecond(root);
        BuildThirdFloor(root);
        BuildStairToThird(root);
        BuildLights(root);
    }

    // The FPSController is intentionally shrunk to ~0.42 so that it fits the
    // ~0.9 m wide cell doors. Its stock step offset (0.3) scales down with it
    // and becomes too small for a staircase, so raise it. The near clip plane
    // is handled separately (0.05) so it can never poke through a wall.
    static void FixPlayerController()
    {
        var player = GameObject.FindWithTag("Player");
        if (player == null) return;

        var scale = new Vector3(0.42126182f, 0.42126182f, 0.42126182f);
        if (player.transform.localScale != scale)
            player.transform.localScale = scale;

        var controller = player.GetComponent<CharacterController>();
        if (controller != null && controller.stepOffset < 0.6f)
        {
            controller.stepOffset = 0.6f;
            Debug.Log("[PrisonFinisher] CharacterController step offset raised to 0.6.");
        }
    }

    static void Backup()
    {
        try
        {
            string project = Directory.GetCurrentDirectory();
            string src = Path.Combine(project, ScenePath.Replace('/', Path.DirectorySeparatorChar));
            string dir = Path.Combine(project, "Library", "PrisonFinisher");
            Directory.CreateDirectory(dir);
            // Keep the first backup; never overwrite it with an already-built scene.
            string dst = Path.Combine(dir, "map_indor.before.unity");
            if (File.Exists(src) && !File.Exists(dst))
                File.Copy(src, dst, false);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[PrisonFinisher] Backup failed: " + e.Message);
        }
    }

    static void LoadMaterials()
    {
        _wall = LoadMat("room_walls");
        _floor = LoadMat("Floor_no_temneee");
        _ceiling = LoadMat("white");
        _metal = LoadMat("metall");
        _window = LoadMat("okna");

        if (_wall == null) _wall = FallbackMat(new Color(0.55f, 0.55f, 0.52f));
        if (_floor == null) _floor = FallbackMat(new Color(0.35f, 0.35f, 0.35f));
        if (_ceiling == null) _ceiling = _wall;
        if (_metal == null) _metal = _wall;
        if (_window == null) _window = _wall;
    }

    static Material LoadMat(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Material>("Assets/materials_map_indor/" + name + ".mat");
    }

    static Material FallbackMat(Color c)
    {
        var shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
        var m = new Material(shader);
        m.color = c;
        return m;
    }

    // ------------------------------------------------------------- 2nd floor

    static void BuildSecondFloor(Transform root)
    {
        var g = new GameObject("F2").transform;
        g.SetParent(root, false);

        // Floor plates that were missing above the corridor and the old stair room.
        Box(g, "F2_CorridorFloor", new Vector3(-0.425f, 2.07f, 7.81f), new Vector3(3.55f, 0.12f, 23.82f), _floor);
        Box(g, "F2_Walkway", new Vector3(0.45f, 2.07f, 21.86f), new Vector3(1.8f, 0.12f, 4.28f), _floor);
        Box(g, "F2_HallFrontFloor", new Vector3(4.28f, 2.07f, 21.86f), new Vector3(6.24f, 0.12f, 4.28f), _floor);

        // Ceiling over the left cell wing and the corridor. The hall ceiling is
        // provided by the third-floor plates, so it is not duplicated here.
        Box(g, "F2_LeftCeiling", new Vector3(-2.5f, 4.29f, 7.81f), new Vector3(7.4f, 0.12f, 23.82f), _ceiling);

        // The right wing already has its 2nd-floor outer walls, corridor wall and
        // window in the scene. Only the missing left-wing and corridor walls are
        // added here, otherwise the new walls would cover the existing doorway.
        Box(g, "F2_WallWest", new Vector3(-6.15f, 3.235f, 7.81f), new Vector3(T, 2.31f, 23.82f), _wall);
        Box(g, "F2_WallNorth", new Vector3(-2.505f, 3.235f, -4.1f), new Vector3(7.29f, 2.31f, T), _wall);
        // Closes the left wing and the hall's north-west corner (x -8..-2).
        Box(g, "F2_WallSouthWest", new Vector3(-5.0f, 3.235f, 19.72f), new Vector3(6.0f, 2.31f, T), _wall);

        // Corridor west wall with cell doors (same door positions as the ground floor).
        float[] doors =
        {
            -1.24f, -0.35f,
             3.49f,  4.38f,
             8.23f,  9.12f,
            13.08f, 13.97f,
            17.82f, 18.71f
        };
        WallAlongZ(g, "F2_CorridorWallWest", -2.12f, 2.08f, 4.39f, -4.1f, 19.72f, T, _wall, doors);

        // Left-wing cell partitions above the ground floor ones.
        float[] partitionZ = { 0.6f, 5.4f, 10.2f, 15.0f };
        foreach (float z in partitionZ)
            Box(g, "F2_PartitionWest_" + z, new Vector3(-4.135f, 3.235f, z), new Vector3(4.03f, 2.31f, T), _wall);

        // Window recesses on the outer walls (decorative, the wall stays sealed).
        for (int i = 0; i < 5; i++)
        {
            float z = -1.8f + i * 4.8f;
            Box(g, "F2_WindowWest_" + i, new Vector3(-6.26f, 3.05f, z), new Vector3(0.03f, 1.05f, 1.5f), _window);
            Box(g, "F2_WindowEast_" + i, new Vector3(5.42f, 3.05f, z), new Vector3(0.03f, 1.05f, 1.5f), _window);
        }

        // Landing that bridges the top of the first flight and the walkway.
        Box(g, "F2_StairLanding", new Vector3(-1.25f, 2.07f, 19.96f), new Vector3(1.6f, 0.12f, 0.48f), _floor);

        // Guard rails around the stair opening. The stair itself enters from the
        // north (landing), so the west, south and east sides are closed off.
        Box(g, "F2_Rail", new Vector3(-0.44f, 2.605f, 22.0f), new Vector3(0.06f, 0.95f, 3.9f), _metal);
        Box(g, "F2_RailSouth", new Vector3(-1.25f, 2.605f, 24.0f), new Vector3(1.6f, 0.95f, 0.06f), _metal);
        Box(g, "F2_RailWest", new Vector3(-2.02f, 2.605f, 22.1f), new Vector3(0.06f, 0.95f, 3.8f), _metal);
    }

    // ------------------------------------------------------------ stair 1 -> 2

    static void BuildStairToSecond(Transform root)
    {
        var g = new GameObject("Stair_1_2").transform;
        g.SetParent(root, false);

        const int steps = 14;
        const float x1 = -2.05f;
        const float x2 = -0.5f;
        const float zStart = 23.95f;   // bottom, ground floor
        const float zEnd = 19.72f;     // top, second floor
        float rise = (L2 - L1) / steps;
        float tread = (zStart - zEnd) / steps;

        for (int i = 0; i < steps; i++)
        {
            float top = (i + 1) * rise;
            float zTop = zStart - i * tread;
            float zBot = zStart - (i + 1) * tread;
            Box(g, "Step_" + i,
                new Vector3((x1 + x2) * 0.5f, top * 0.5f, (zTop + zBot) * 0.5f),
                new Vector3(x2 - x1, top, zTop - zBot),
                _metal);
        }

        // Sloped handrail along the open (east) side of the flight.
        var rail = Box(g, "Rail", new Vector3(-0.58f, 2.141f, 21.835f), new Vector3(0.06f, 0.06f, 4.67f), _metal);
        rail.transform.rotation = Quaternion.Euler(25.07f, 0f, 0f);
        Box(g, "RailPostBottom", new Vector3(-0.58f, 0.652f, 23.95f), new Vector3(0.06f, 1.0f, 0.06f), _metal);
        Box(g, "RailPostTop", new Vector3(-0.58f, 2.63f, 19.72f), new Vector3(0.06f, 1.0f, 0.06f), _metal);
    }

    // ------------------------------------------------------------- 3rd floor

    static void CutHallCeilingForStairwell()
    {
        // The hall ceiling is one big plate. Remove it; it is rebuilt with a hole.
        var target = new Vector3(-0.16f, 4.34f, 26.37f);
        var colliders = UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var c in colliders)
        {
            var b = c.bounds;
            if (Mathf.Abs(b.center.x - target.x) < 0.25f &&
                Mathf.Abs(b.center.y - target.y) < 0.08f &&
                Mathf.Abs(b.center.z - target.z) < 0.35f &&
                b.size.x > 14f && b.size.z > 13f)
            {
                UnityEngine.Object.DestroyImmediate(c.gameObject);
                return;
            }
        }
        Debug.Log("[PrisonFinisher] Hall ceiling already open (no plate to cut).");
    }

    // The hall/corridor ceiling is also the 2nd floor. The ground->2nd stair
    // rises through it, so open a hole above the flight. The original thin
    // plates are replaced once by pieces around the hole; a marker keeps later
    // rebuilds from deleting the floor a second time.
    static void CutSecondFloorForStairwell()
    {
        const string markerName = "GEN_PrisonFloorCut";
        if (GameObject.Find(markerName) != null) return;

        const float hx0 = -2.06f, hx1 = -0.49f;
        const float hz0 = 19.75f, hz1 = 24.02f;

        var colliders = UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var victims = new List<BoxCollider>();
        foreach (var c in colliders)
        {
            var b = c.bounds;
            if (b.max.y < 2.05f || b.min.y > 2.25f) continue;   // only the 2.13 m floor plates
            if (b.size.y > 0.3f) continue;                      // skip walls
            if (b.max.x <= hx0 || b.min.x >= hx1) continue;
            if (b.max.z <= hz0 || b.min.z >= hz1) continue;
            victims.Add(c);
        }
        if (victims.Count == 0) return;

        var root = new GameObject(markerName).transform;
        int n = 0;
        foreach (var c in victims)
        {
            var b = c.bounds;
            var go = c.gameObject;
            var mr = go.GetComponent<MeshRenderer>();
            var mat = mr != null ? mr.sharedMaterial : _floor;
            UnityEngine.Object.DestroyImmediate(go);

            float ix0 = Mathf.Max(b.min.x, hx0);
            float ix1 = Mathf.Min(b.max.x, hx1);
            float iz0 = Mathf.Max(b.min.z, hz0);
            float iz1 = Mathf.Min(b.max.z, hz1);
            float y = b.center.y, h = b.size.y;

            if (ix0 - b.min.x > 0.001f)
                Box(root, "FloorCut_" + n++, new Vector3((b.min.x + ix0) * 0.5f, y, b.center.z),
                    new Vector3(ix0 - b.min.x, h, b.size.z), mat);
            if (b.max.x - ix1 > 0.001f)
                Box(root, "FloorCut_" + n++, new Vector3((ix1 + b.max.x) * 0.5f, y, b.center.z),
                    new Vector3(b.max.x - ix1, h, b.size.z), mat);
            if (iz0 - b.min.z > 0.001f)
                Box(root, "FloorCut_" + n++, new Vector3((ix0 + ix1) * 0.5f, y, (b.min.z + iz0) * 0.5f),
                    new Vector3(ix1 - ix0, h, iz0 - b.min.z), mat);
            if (b.max.z - iz1 > 0.001f)
                Box(root, "FloorCut_" + n++, new Vector3((ix0 + ix1) * 0.5f, y, (iz1 + b.max.z) * 0.5f),
                    new Vector3(ix1 - ix0, h, b.max.z - iz1), mat);
        }
        Debug.Log("[PrisonFinisher] 2nd-floor stair opening cut (" + victims.Count + " plates).");
    }

    static void BuildThirdFloor(Transform root)
    {
        var g = new GameObject("F3").transform;
        g.SetParent(root, false);

        // Floor plates around the stairwell hole.
        // North edge sits on the 3rd-floor north wall so it does not z-fight with
        // the 2nd-floor ceiling over the cell block.
        Box(g, "F3_FloorWest", new Vector3(-1.105f, 4.30f, 26.645f), new Vector3(13.91f, 0.1f, 13.89f), _floor);
        Box(g, "F3_FloorEastNorth", new Vector3(6.795f, 4.30f, 22.25f), new Vector3(1.89f, 0.1f, 5.1f), _floor);
        Box(g, "F3_FloorEastSouth", new Vector3(6.795f, 4.30f, 33.295f), new Vector3(1.89f, 0.1f, 0.59f), _floor);
        Box(g, "F3_StairLanding", new Vector3(6.625f, 4.30f, 25.2f), new Vector3(1.55f, 0.1f, 0.8f), _floor);

        // Walls.
        Box(g, "F3_WallWest", new Vector3(-8.0f, 5.425f, 26.6f), new Vector3(T, 2.25f, 13.8f), _wall);
        Box(g, "F3_WallEast", new Vector3(7.4f, 5.425f, 26.6f), new Vector3(T, 2.25f, 13.8f), _wall);
        Box(g, "F3_WallNorth", new Vector3(-0.3f, 5.425f, 19.7f), new Vector3(15.4f, 2.25f, T), _wall);
        Box(g, "F3_WallSouth", new Vector3(-0.3f, 5.425f, 33.5f), new Vector3(15.4f, 2.25f, T), _wall);

        // Roof.
        Box(g, "F3_Roof", new Vector3(-0.3f, 6.475f, 26.6f), new Vector3(15.6f, 0.15f, 14.0f), _wall);

        // Decorative windows on the third floor.
        for (int i = 0; i < 4; i++)
        {
            float z = 21.6f + i * 3.2f;
            Box(g, "F3_WindowWest_" + i, new Vector3(-8.11f, 5.55f, z), new Vector3(0.03f, 1.05f, 1.7f), _window);
            Box(g, "F3_WindowEast_" + i, new Vector3(7.51f, 5.55f, z), new Vector3(0.03f, 1.05f, 1.7f), _window);
        }

        // Rails on the open (west and south) sides of the stairwell.
        Box(g, "F3_Rail", new Vector3(5.82f, 4.78f, 29.3f), new Vector3(0.05f, 0.85f, 7.4f), _metal);
        Box(g, "F3_RailSouth", new Vector3(6.62f, 4.78f, 33.0f), new Vector3(1.55f, 0.85f, 0.05f), _metal);
    }

    // ------------------------------------------------------------ stair 2 -> 3

    static void BuildStairToThird(Transform root)
    {
        var g = new GameObject("Stair_2_3").transform;
        g.SetParent(root, false);

        const int steps = 14;
        const float x1 = 5.9f;
        const float x2 = 7.38f;
        const float zStart = 32.8f;   // bottom, second floor
        const float zEnd = 25.0f;     // top, third floor
        float rise = (L3 - L2) / steps;
        float tread = (zStart - zEnd) / steps;

        for (int i = 0; i < steps; i++)
        {
            float top = L2 + (i + 1) * rise;
            float zTop = zStart - i * tread;
            float zBot = zStart - (i + 1) * tread;
            float height = top - L2;
            Box(g, "Step_" + i,
                new Vector3((x1 + x2) * 0.5f, L2 + height * 0.5f, (zTop + zBot) * 0.5f),
                new Vector3(x2 - x1, height, zTop - zBot),
                _metal);
        }

        // Sloped handrail along the open (west) side of the flight.
        var rail = Box(g, "Rail", new Vector3(5.96f, 4.314f, 28.9f), new Vector3(0.06f, 0.06f, 8.07f), _metal);
        rail.transform.rotation = Quaternion.Euler(14.75f, 0f, 0f);
        Box(g, "RailPostBottom", new Vector3(5.96f, 2.787f, 32.8f), new Vector3(0.06f, 1.0f, 0.06f), _metal);
        Box(g, "RailPostTop", new Vector3(5.96f, 4.82f, 25.0f), new Vector3(0.06f, 1.04f, 0.06f), _metal);
    }

    // ------------------------------------------------------------------ lights

    static void BuildLights(Transform root)
    {
        var g = new GameObject("Lights").transform;
        g.SetParent(root, false);

        Vector3[] second =
        {
            new Vector3(-4f, 3.1f, 1.5f),
            new Vector3(-4f, 3.1f, 11.5f),
            new Vector3(3.2f, 3.1f, 1.5f),
            new Vector3(3.2f, 3.1f, 11.5f),
            new Vector3(0f, 3.1f, 21.9f),
            new Vector3(-5f, 3.1f, 29f),
            new Vector3(4f, 3.1f, 30f)
        };
        Vector3[] third =
        {
            new Vector3(-4f, 5.3f, 23f),
            new Vector3(3f, 5.3f, 27f),
            new Vector3(0f, 5.3f, 32f)
        };

        for (int i = 0; i < second.Length; i++) Lamp(g, "Lamp_F2_" + i, second[i]);
        for (int i = 0; i < third.Length; i++) Lamp(g, "Lamp_F3_" + i, third[i]);
    }

    static void Lamp(Transform parent, string name, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 9f;
        light.intensity = 1.6f;
        light.color = new Color(1f, 0.94f, 0.82f);
        light.shadows = LightShadows.None;

        var bulb = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bulb.name = "Bulb";
        UnityEngine.Object.DestroyImmediate(bulb.GetComponent<Collider>());
        bulb.transform.SetParent(parent, false);
        bulb.transform.position = pos + Vector3.up * 0.1f;
        bulb.transform.localScale = new Vector3(0.22f, 0.08f, 0.22f);
        var r = bulb.GetComponent<MeshRenderer>();
        if (r != null) r.sharedMaterial = _ceiling;
    }

    // ----------------------------------------------------------------- helpers

    static void WallAlongZ(Transform parent, string name, float x, float yBottom, float yTop,
                           float z1, float z2, float thickness, Material mat, float[] doorEdges)
    {
        float cursor = z1;
        int index = 0;
        for (int i = 0; i + 1 < doorEdges.Length; i += 2)
        {
            float a = doorEdges[i];
            float b = doorEdges[i + 1];
            if (a > cursor)
            {
                Box(parent, name + "_" + index++,
                    new Vector3(x, (yBottom + yTop) * 0.5f, (cursor + a) * 0.5f),
                    new Vector3(thickness, yTop - yBottom, a - cursor), mat);
            }
            cursor = b;
        }
        if (cursor < z2)
        {
            Box(parent, name + "_" + index++,
                new Vector3(x, (yBottom + yTop) * 0.5f, (cursor + z2) * 0.5f),
                new Vector3(thickness, yTop - yBottom, z2 - cursor), mat);
        }

        // Lintels above the door openings.
        const float lintelBottom = 4.13f;
        for (int i = 0; i + 1 < doorEdges.Length; i += 2)
        {
            float a = doorEdges[i];
            float b = doorEdges[i + 1];
            Box(parent, name + "_Lintel" + (i / 2),
                new Vector3(x, (lintelBottom + yTop) * 0.5f, (a + b) * 0.5f),
                new Vector3(thickness, yTop - lintelBottom, b - a), mat);
        }
    }

    static GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = size;

        var renderer = go.GetComponent<MeshRenderer>();
        if (renderer != null && mat != null) renderer.sharedMaterial = mat;
        return go;
    }

    static GameObject FindByName(string name)
    {
        var transforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var t in transforms)
            if (t != null && t.name == name) return t.gameObject;
        return null;
    }
}
