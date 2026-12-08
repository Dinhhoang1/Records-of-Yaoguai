using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class SceneTool
{
    public static string OpenPhuBan()
    {
        if (SceneManager.GetActiveScene().isDirty) return "DIRTY";
        EditorSceneManager.OpenScene("Assets/Scenes/phubanscreen.unity", OpenSceneMode.Single);
        return SceneManager.GetActiveScene().path;
    }
}
