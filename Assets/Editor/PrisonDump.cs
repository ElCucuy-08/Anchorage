using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PrisonDump
{
    const string ScenePath = "Assets/Scene/map_indor.unity";

    [MenuItem("Anchorage/Тюрьма/Дамп иерархии")]
    public static void DumpHierarchy()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var sb = new StringBuilder();
        sb.AppendLine("SCENE: " + scene.path);
        foreach (var root in scene.GetRootGameObjects())
            Dump(root.transform, sb, 0);
        File.WriteAllText("PrisonHierarchy.txt", sb.ToString());
        Debug.Log("[PrisonDump] saved PrisonHierarchy.txt");
    }

    static void Dump(Transform t, StringBuilder sb, int depth)
    {
        var go = t.gameObject;
        string indent = new string(' ', depth * 2);
        sb.Append(indent).Append(go.name)
          .Append("  pos=").Append(Fmt(t.position))
          .Append(" local=").Append(Fmt(t.localPosition))
          .Append(" rot=").Append(Fmt(t.localEulerAngles))
          .Append(" scale=").Append(Fmt(t.localScale))
          .Append(" active=").Append(go.activeSelf);
        var rend = go.GetComponent<Renderer>();
        if (rend != null && rend.sharedMaterial != null)
            sb.Append(" mat=").Append(rend.sharedMaterial.name);
        var box = go.GetComponent<BoxCollider>();
        if (box != null)
            sb.Append(" box=").Append(Fmt(box.size)).Append(" c=").Append(Fmt(box.center));
        sb.AppendLine();
        for (int i = 0; i < t.childCount; i++)
            Dump(t.GetChild(i), sb, depth + 1);
    }

    static string Fmt(Vector3 v) => $"({v.x:F2},{v.y:F2},{v.z:F2})";
}
