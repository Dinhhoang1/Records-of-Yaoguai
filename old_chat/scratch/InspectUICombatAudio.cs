using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Text;

public static class InspectUICombatAudio
{
    public static string Go()
    {
        var sb = new StringBuilder();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/UICombat.unity", OpenSceneMode.Single);
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var src in root.GetComponentsInChildren<AudioSource>(true))
            {
                sb.AppendLine($"AudioSource on '{src.gameObject.name}' (active={src.gameObject.activeInHierarchy}, enabled={src.enabled}): clip={(src.clip != null ? src.clip.name : "NULL")}, res={(src.resource != null ? src.resource.name : "NULL")}, vol={src.volume}, playOnAwake={src.playOnAwake}, loop={src.loop}");
            }
            foreach (var bc in root.GetComponentsInChildren<BattleController>(true))
            {
                sb.AppendLine($"BattleController on '{bc.gameObject.name}'");
            }
        }
        return sb.ToString();
    }
}
