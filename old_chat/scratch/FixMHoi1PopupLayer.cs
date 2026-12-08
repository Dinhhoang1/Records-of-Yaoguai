using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class FixMHoi1PopupLayer
{
    public static string Apply()
    {
        if (SceneManager.GetActiveScene().isDirty)
        {
            return "ABORT: Active scene is dirty.";
        }

        EditorSceneManager.OpenScene("Assets/Scenes/MHoi1.unity", OpenSceneMode.Single);

        GameObject popupGo = null;
        foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (t.name == "ChestRewardPopup" && t.gameObject.scene.IsValid())
            {
                popupGo = t.gameObject;
                break;
            }
        }
        if (popupGo == null) return "ERROR: ChestRewardPopup not found";

        // Move ChestRewardPopup to the very front (last sibling inside SafeArea)
        popupGo.transform.SetAsLastSibling();

        // Ensure dark dim backdrop behind popup so map monsters don't bleed through
        var bgImg = popupGo.GetComponent<Image>();
        if (bgImg != null)
        {
            bgImg.color = new Color(0f, 0f, 0f, 0.76f);
            bgImg.raycastTarget = true;
        }
        var popupRt = popupGo.GetComponent<RectTransform>();
        popupRt.anchorMin = Vector2.zero;
        popupRt.anchorMax = Vector2.one;
        popupRt.offsetMin = Vector2.zero;
        popupRt.offsetMax = Vector2.zero;

        var popupBox = popupGo.transform.Find("PopupBox") as RectTransform;
        if (popupBox != null)
        {
            var chestArt = popupBox.Find("OpenChestArt") as RectTransform;
            if (chestArt != null)
            {
                chestArt.anchoredPosition = new Vector2(0f, 130f);
                chestArt.sizeDelta = new Vector2(360f, 360f);
            }

            var titleTf = popupBox.Find("PopupTitle");
            if (titleTf != null)
            {
                var titleRt = titleTf.GetComponent<RectTransform>();
                titleRt.anchoredPosition = new Vector2(0f, -65f);
                var tmp = titleTf.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.color = new Color(0.32f, 0.14f, 0.04f, 1f);
                    tmp.fontSize = 48f;
                }
            }
        }

        // Also ensure PauseUI and ResultPopup are last siblings in UICombat.unity
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();

        EditorSceneManager.OpenScene("Assets/Scenes/UICombat.unity", OpenSceneMode.Single);
        foreach (string pName in new[] { "ResultPopup", "PauseUI" })
        {
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (t.name == pName && t.gameObject.scene.IsValid())
                {
                    t.SetAsLastSibling();
                }
            }
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();

        EditorSceneManager.OpenScene("Assets/Scenes/MHoi1.unity", OpenSceneMode.Single);
        return "OK: Fixed ChestRewardPopup order/backdrop and UICombat popup layer order.";
    }
}
