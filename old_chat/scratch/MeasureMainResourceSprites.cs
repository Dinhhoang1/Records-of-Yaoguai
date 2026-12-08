using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using System.Text;

public static class MeasureMainResourceSprites
{
    public static string Go()
    {
        var sb = new StringBuilder();
        EditorSceneManager.OpenScene("Assets/Scenes/mainscreen.unity", OpenSceneMode.Single);
        var iconGroup = GameObject.Find("Canvas/SafeArea/TopHUD/TaiNguyen/icon");
        foreach (Transform c in iconGroup.transform)
        {
            var img = c.GetComponent<Image>();
            var sp = img.sprite;
            sb.AppendLine($"icon {c.name}: pos={(c as RectTransform).anchoredPosition}, size={(c as RectTransform).sizeDelta}, preserveAspect={img.preserveAspect}, sprite={sp.name}, rect={sp.rect}, pivot={sp.pivot}");
        }
        var bgGroup = GameObject.Find("Canvas/SafeArea/TopHUD/TaiNguyen/Khungnen");
        foreach (Transform c in bgGroup.transform)
        {
            var img = c.GetComponent<Image>();
            var sp = img.sprite;
            sb.AppendLine($"bg {c.name}: pos={(c as RectTransform).anchoredPosition}, size={(c as RectTransform).sizeDelta}, type={img.type}, sprite={sp.name}, rect={sp.rect}");
        }
        return sb.ToString();
    }
}
