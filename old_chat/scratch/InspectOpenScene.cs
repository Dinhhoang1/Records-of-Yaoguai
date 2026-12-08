using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class InspectOpenScene
{
    public static string Dump()
    {
        var s = SceneManager.GetActiveScene();
        var sb = new StringBuilder();
        sb.AppendLine($"Scene={s.path}, isDirty={s.isDirty}");
        foreach (var root in s.GetRootGameObjects())
        {
            DumpNode(root.transform, 0, sb);
        }
        return sb.ToString();
    }

    private static void DumpNode(Transform t, int depth, StringBuilder sb)
    {
        sb.Append(' ', depth * 2).Append("- ").Append(t.name);
        if (!t.gameObject.activeSelf) sb.Append(" [inactive]");
        sb.AppendLine();
        for (int i = 0; i < t.childCount; i++)
        {
            DumpNode(t.GetChild(i), depth + 1, sb);
        }
    }
}
