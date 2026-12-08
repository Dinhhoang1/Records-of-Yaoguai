using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class TuneFlameSpeeds
{
    public static string Apply()
    {
        var flames = Object.FindObjectsByType<FloatingFlame>(FindObjectsSortMode.None);
        for (int i = 0; i < flames.Length; i++)
        {
            var so = new SerializedObject(flames[i]);
            so.FindProperty("floatSpeedY").floatValue = 0.48f + (i % 3) * 0.08f;
            so.FindProperty("swaySpeedX").floatValue = 0.36f + (i % 3) * 0.06f;
            so.FindProperty("tiltAmplitudeDeg").floatValue = 5.5f;
            so.FindProperty("stretchAmountY").floatValue = 0.075f;
            so.FindProperty("squashAmountX").floatValue = 0.045f;
            so.FindProperty("flickerSpeed").floatValue = 1.5f + (i % 3) * 0.2f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        var spawner = Object.FindFirstObjectByType<SpiritEmberSpawner>();
        if (spawner != null)
        {
            var soS = new SerializedObject(spawner);
            soS.FindProperty("emberCount").intValue = 20;
            soS.FindProperty("minRiseDuration").floatValue = 12.0f;
            soS.FindProperty("maxRiseDuration").floatValue = 20.0f;
            soS.FindProperty("maxTiltDeg").floatValue = 10.0f;
            soS.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        return $"OK: Tuned {flames.Length} FloatingFlames and SpiritEmberSpawner to slow fluid motion.";
    }
}
