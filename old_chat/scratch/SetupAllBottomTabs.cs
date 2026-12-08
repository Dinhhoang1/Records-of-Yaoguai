using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SetupAllBottomTabs
{
    private struct TabDef
    {
        public string btName;
        public string iconName;
        public string glowName;
        public string targetScene;
    }

    private static readonly TabDef[] TabDefs = new[]
    {
        new TabDef { btName = "bt1", iconName = "mainscreen", glowName = "Borderglow",  targetScene = "mainscreen" },
        new TabDef { btName = "bt2", iconName = "hero",       glowName = "borderglow2", targetScene = "heroscreen" },
        new TabDef { btName = "bt3", iconName = "phuban",     glowName = "borderglow3", targetScene = "phubanscreen" },
        new TabDef { btName = "bt4", iconName = "bag",        glowName = "borderglow4", targetScene = "bagscreen" },
        new TabDef { btName = "bt5", iconName = "sum",        glowName = "borderglow5", targetScene = "sumscreen" },
    };

    private static readonly string[] Scenes = new[]
    {
        "Assets/Scenes/mainscreen.unity",
        "Assets/Scenes/heroscreen.unity",
        "Assets/Scenes/phubanscreen.unity",
        "Assets/Scenes/bagscreen.unity",
        "Assets/Scenes/sumscreen.unity",
        "Assets/Scenes/dogiamscreen.unity",
        "Assets/Scenes/daocuscreen.unity",
        "Assets/Scenes/quascreen.unity",
    };

    public static string ApplyAll()
    {
        if (SceneManager.GetActiveScene().isDirty)
        {
            return "ABORT: Active scene has unsaved changes.";
        }

        Sprite glowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/AssetChuan/vien trang.png");
        AudioClip clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/click-sound.wav");
        if (glowSprite == null) return "ERROR: Could not load Assets/AssetChuan/vien trang.png";

        int updated = 0;
        foreach (string scenePath in Scenes)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var active = SceneManager.GetActiveScene();
            string sceneName = active.name;
            string highlightedScene = ResolveHighlight(sceneName);

            var canvasGo = GameObject.Find("Canvas");
            if (canvasGo != null)
            {
                var resp = canvasGo.GetComponent<ResponsiveCanvasScaler>();
                if (resp == null) resp = canvasGo.AddComponent<ResponsiveCanvasScaler>();
                var soResp = new SerializedObject(resp);
                soResp.FindProperty("referenceResolution").vector2Value = new Vector2(1080f, 1920f);
                soResp.ApplyModifiedPropertiesWithoutUndo();
            }

            Transform barTf = FindBottomBar(canvasGo != null ? canvasGo.transform : null);
            if (barTf == null) continue;

            var tabMgr = barTf.GetComponent<BottomTabManager>();
            if (tabMgr == null) tabMgr = barTf.gameObject.AddComponent<BottomTabManager>();

            var soMgr = new SerializedObject(tabMgr);
            var tabsProp = soMgr.FindProperty("tabs");
            tabsProp.arraySize = TabDefs.Length;

            for (int i = 0; i < TabDefs.Length; i++)
            {
                TabDef def = TabDefs[i];
                Transform btTf = barTf.Find(def.btName);
                if (btTf == null) continue;

                Transform iconTf = btTf.Find(def.iconName);
                Button parentBtn = btTf.GetComponent<Button>();
                if (parentBtn == null) parentBtn = btTf.gameObject.AddComponent<Button>();

                if (iconTf != null)
                {
                    var childBtn = iconTf.GetComponent<Button>();
                    if (childBtn != null) UnityEngine.Object.DestroyImmediate(childBtn);

                    var iconImg = iconTf.GetComponent<Image>();
                    if (iconImg != null) parentBtn.targetGraphic = iconImg;

                    if (def.btName == "bt1")
                    {
                        var txt = iconTf.GetComponentInChildren<Text>(true);
                        if (txt != null)
                        {
                            txt.text = "Chính";
                            var tr = txt.GetComponent<RectTransform>();
                            tr.anchoredPosition = new Vector2(tr.anchoredPosition.x, 21f);
                        }
                    }
                }

                // Ensure Borderglow exists behind icon
                Transform glowTf = btTf.Find(def.glowName) ?? btTf.Find("Borderglow");
                if (glowTf == null)
                {
                    var glowGo = new GameObject(def.glowName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    glowTf = glowGo.transform;
                    glowTf.SetParent(btTf, false);
                }

                glowTf.SetAsFirstSibling();
                var glowRect = glowTf.GetComponent<RectTransform>();
                glowRect.anchorMin = new Vector2(0f, 0f);
                glowRect.anchorMax = new Vector2(1f, 0f);
                glowRect.pivot = new Vector2(0.5f, 0f);
                glowRect.anchoredPosition = Vector2.zero;
                glowRect.sizeDelta = new Vector2(0f, 258.6f);

                var glowImg = glowTf.GetComponent<Image>();
                glowImg.sprite = glowSprite;
                glowImg.color = new Color(1f, 0.86f, 0.48f, 0.48f);
                glowImg.raycastTarget = false;

                bool isCurrent = string.Equals(def.targetScene, highlightedScene, StringComparison.OrdinalIgnoreCase);
                glowTf.gameObject.SetActive(isCurrent);

                var elem = tabsProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("targetSceneName").stringValue = def.targetScene;
                elem.FindPropertyRelative("button").objectReferenceValue = parentBtn;
                elem.FindPropertyRelative("activeGlow").objectReferenceValue = glowTf.gameObject;
                elem.FindPropertyRelative("iconTransform").objectReferenceValue = iconTf != null ? iconTf.GetComponent<RectTransform>() : null;
            }

            if (clickClip != null)
            {
                soMgr.FindProperty("tabClickSound").objectReferenceValue = clickClip;
            }
            soMgr.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(active);
            EditorSceneManager.SaveOpenScenes();
            updated++;
        }

        EditorSceneManager.OpenScene("Assets/Scenes/mainscreen.unity", OpenSceneMode.Single);
        AssetDatabase.SaveAssets();
        return $"OK: Updated BottomTabManager, glowing border, and active icon pop on {updated} scenes.";
    }

    private static Transform FindBottomBar(Transform canvas)
    {
        if (canvas == null) return null;
        var direct = canvas.Find("Button");
        if (direct != null && direct.Find("bt1") != null) return direct;
        var safe = canvas.Find("SafeArea");
        if (safe != null)
        {
            var sb = safe.Find("Button");
            if (sb != null && sb.Find("bt1") != null) return sb;
        }
        return null;
    }

    private static string ResolveHighlight(string activeScene)
    {
        switch (activeScene)
        {
            case "dogiamscreen":
            case "updatehero":
                return "heroscreen";
            case "MHoi1":
                return "phubanscreen";
            case "daocuscreen":
            case "quascreen":
                return "sumscreen";
            default:
                return activeScene;
        }
    }
}
