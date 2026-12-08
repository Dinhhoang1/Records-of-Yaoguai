using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using System.Text;

public static class SyncBottomBarsAllScenes
{
    public static string Go()
    {
        var sb = new StringBuilder();
        int updatedScenes = 0;

        string[] scenes =
        {
            "Assets/Scenes/mainscreen.unity",
            "Assets/Scenes/heroscreen.unity",
            "Assets/Scenes/dogiamscreen.unity",
            "Assets/Scenes/phubanscreen.unity",
            "Assets/Scenes/bagscreen.unity",
            "Assets/Scenes/sumscreen.unity",
            "Assets/Scenes/daocuscreen.unity",
            "Assets/Scenes/quascreen.unity"
        };

        string[] iconNames = { "mainscreen", "hero", "phuban", "bag", "sum" };

        foreach (var path in scenes)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            BottomTabManager mgr = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                mgr = root.GetComponentInChildren<BottomTabManager>(true);
                if (mgr != null) break;
            }
            if (mgr == null) continue;

            var barRt = mgr.GetComponent<RectTransform>();
            if (barRt != null)
            {
                barRt.anchorMin = new Vector2(0f, 0f);
                barRt.anchorMax = new Vector2(1f, 0f);
                barRt.pivot = new Vector2(0.5f, 0f);
                barRt.anchoredPosition = Vector2.zero;
                barRt.sizeDelta = new Vector2(0f, 262.4f);
            }

            var hlg = mgr.GetComponent<HorizontalLayoutGroup>();
            if (hlg != null)
            {
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = true;
                hlg.childForceExpandHeight = true;
                hlg.spacing = 0f;
                hlg.padding = new RectOffset(0, 0, 0, 0);
            }

            var soMgr = new SerializedObject(mgr);
            soMgr.FindProperty("activeIconScale").floatValue = 1.07f;
            soMgr.FindProperty("activeIconLiftY").floatValue = 4f;
            soMgr.ApplyModifiedPropertiesWithoutUndo();

            for (int i = 0; i < mgr.transform.childCount && i < iconNames.Length; i++)
            {
                Transform bt = mgr.transform.GetChild(i);

                // Normalize Borderglow to stay cleanly within cell bounds
                for (int c = 0; c < bt.childCount; c++)
                {
                    Transform child = bt.GetChild(c);
                    if (child.name.ToLower().Contains("border"))
                    {
                        var gRt = child.GetComponent<RectTransform>();
                        if (gRt != null)
                        {
                            gRt.anchorMin = Vector2.zero;
                            gRt.anchorMax = Vector2.one;
                            gRt.offsetMin = new Vector2(2f, 2f);
                            gRt.offsetMax = new Vector2(-2f, -2f);
                        }
                    }
                }

                Transform iconTf = bt.Find(iconNames[i]);
                if (iconTf != null)
                {
                    var iconRt = iconTf.GetComponent<RectTransform>();
                    iconRt.anchorMin = new Vector2(0.5f, 0.5f);
                    iconRt.anchorMax = new Vector2(0.5f, 0.5f);
                    iconRt.pivot = new Vector2(0.5f, 0.5f);
                    iconRt.anchoredPosition = new Vector2(0f, 4f);
                    iconRt.sizeDelta = new Vector2(174f, 224f);
                    iconRt.localScale = Vector3.one;

                    var iconImg = iconTf.GetComponent<Image>();
                    if (iconImg != null) iconImg.preserveAspect = true;

                    if (iconTf.childCount > 0)
                    {
                        Transform lblTf = iconTf.GetChild(0);
                        var lblRt = lblTf.GetComponent<RectTransform>();
                        if (lblRt != null)
                        {
                            lblRt.anchorMin = new Vector2(0f, 0f);
                            lblRt.anchorMax = new Vector2(1f, 0f);
                            lblRt.pivot = new Vector2(0.5f, 0f);
                            lblRt.anchoredPosition = new Vector2(0f, 8f);
                            lblRt.sizeDelta = new Vector2(0f, 42f);
                        }
                        var txt = lblTf.GetComponent<Text>();
                        if (txt != null)
                        {
                            txt.alignment = TextAnchor.LowerCenter;
                            txt.fontSize = 27;
                        }
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            updatedScenes++;
            sb.AppendLine($"Synced: {path}");
        }

        sb.AppendLine($"OK: Synced bottom bar & icons across {updatedScenes} scenes.");
        return sb.ToString();
    }
}
