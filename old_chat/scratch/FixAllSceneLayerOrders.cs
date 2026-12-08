using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FixAllSceneLayerOrders
{
    public static string ApplyAll()
    {
        if (SceneManager.GetActiveScene().isDirty)
        {
            return "ABORT: Active scene has unsaved changes.";
        }

        // 1. heroscreen.unity
        FixScene("Assets/Scenes/heroscreen.unity", (canvas, safe) =>
        {
            // Move active Panel (behind Scroll View) from Canvas into SafeArea
            foreach (var p in FindDirectChildrenByName(canvas, "Panel"))
            {
                if (p.gameObject.activeSelf)
                {
                    p.SetParent(safe, true);
                }
                else
                {
                    // Inactive dim overlay for TranHinhBox
                    p.SetParent(safe, true);
                }
            }
            OrderSafeChildren(safe, new[]
            {
                "Panel", // active background panel first
                "Scroll View",
                "Image",
                "yeuma",
                "dogiam",
                "XepTran",
                "lcvangbvac",
                "Button",
                "TranHinhBox",
                "HeroStorage",
                "Close"
            });
            // Ensure inactive Panel sits right before TranHinhBox
            var tranTf = safe.Find("TranHinhBox");
            foreach (var p in FindDirectChildrenByName(safe, "Panel"))
            {
                if (!p.gameObject.activeSelf && tranTf != null)
                {
                    p.SetSiblingIndex(tranTf.GetSiblingIndex());
                }
                else if (p.gameObject.activeSelf)
                {
                    p.SetAsFirstSibling();
                }
            }
        });

        // 2. dogiamscreen.unity
        FixScene("Assets/Scenes/dogiamscreen.unity", (canvas, safe) =>
        {
            foreach (var p in FindDirectChildrenByName(canvas, "Panel"))
            {
                p.SetParent(safe, true);
            }
            OrderSafeChildren(safe, new[]
            {
                "Panel",
                "Scroll View",
                "Image",
                "yeuma",
                "dogiam",
                "XepTran",
                "lcvangbvac",
                "Button",
                "Panel (1)",
                "TranHinhBox",
                "HeroStorage",
                "Close"
            });
        });

        // 3. sumscreen.unity
        FixScene("Assets/Scenes/sumscreen.unity", (canvas, safe) =>
        {
            OrderSafeChildren(safe, new[]
            {
                "charsum",
                "solgsum",
                "Icon sum",
                "SumButton",
                "Toggle",
                "Toggle (1)",
                "shop",
                "lcvangbvac",
                "Button",
                "SummonResultPopup"
            });
        });

        // 4. daocuscreen.unity
        FixScene("Assets/Scenes/daocuscreen.unity", (canvas, safe) =>
        {
            OrderSafeChildren(safe, new[]
            {
                "Scroll View",
                "shop",
                "lcvangbvac",
                "Button"
            });
        });

        // 5. quascreen.unity
        FixScene("Assets/Scenes/quascreen.unity", (canvas, safe) =>
        {
            OrderSafeChildren(safe, new[]
            {
                "bg (1)",
                "PackScrollView",
                "shop",
                "lcvangbvac",
                "Button"
            });
        });

        // 6. bagscreen.unity
        FixScene("Assets/Scenes/bagscreen.unity", (canvas, safe) =>
        {
            OrderSafeChildren(safe, new[]
            {
                "BagPanel",
                "lcvangbvac",
                "Button"
            });
            var bagPanel = safe.Find("BagPanel") as RectTransform;
            if (bagPanel != null)
            {
                var scroll = bagPanel.Find("item Scroll View");
                var tabs = bagPanel.Find("TopTabs");
                if (scroll != null) scroll.SetAsFirstSibling();
                if (tabs != null) tabs.SetAsLastSibling();
                // Nudge BagPanel down slightly below lcvangbvac so TopTabs never touches VIP/Gold bar
                if (bagPanel.offsetMax.y > -120f)
                {
                    bagPanel.offsetMax = new Vector2(bagPanel.offsetMax.x, -125f);
                }
            }
        });

        // 7. phubanscreen.unity
        FixScene("Assets/Scenes/phubanscreen.unity", (canvas, safe) =>
        {
            OrderSafeChildren(safe, new[]
            {
                "Map",
                "lcvangbvac",
                "Button"
            });
        });

        // 8. MHoi1.unity
        FixScene("Assets/Scenes/MHoi1.unity", (canvas, safe) =>
        {
            OrderSafeChildren(safe, new[]
            {
                "Map",
                "StarRewardBox",
                "BackButton",
                "lcvangbvac",
                "ChestRewardPopup"
            });
        });

        // 9. UICombat.unity
        FixScene("Assets/Scenes/UICombat.unity", (canvas, safe) =>
        {
            OrderSafeChildren(safe, new[]
            {
                "Battlefield",
                "TopHUD",
                "BottomHUD",
                "PauseUI",
                "ResultPopup"
            });
        });

        // 10. updatehero.unity
        FixScene("Assets/Scenes/updatehero.unity", (canvas, safe) =>
        {
            OrderSafeChildren(safe, new[]
            {
                "bg2",
                "Image",
                "HeroStage",
                "Equip",
                "UpgradePanelAndStats",
                "HeroHUD",
                "TopHUD",
                "lcvangbvac"
            });
        });

        EditorSceneManager.OpenScene("Assets/Scenes/heroscreen.unity", OpenSceneMode.Single);
        AssetDatabase.SaveAssets();
        return "OK: Restored exact layer/sibling rendering order across all 10 scenes.";
    }

    private static void FixScene(string scenePath, System.Action<Transform, Transform> action)
    {
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var canvas = GameObject.Find("Canvas")?.transform;
        if (canvas == null) return;
        var safe = canvas.Find("SafeArea") ?? canvas;
        action(canvas, safe);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
    }

    private static List<Transform> FindDirectChildrenByName(Transform parent, string name)
    {
        var list = new List<Transform>();
        for (int i = 0; i < parent.childCount; i++)
        {
            var c = parent.GetChild(i);
            if (c.name == name) list.Add(c);
        }
        return list;
    }

    private static void OrderSafeChildren(Transform safe, string[] orderedNames)
    {
        foreach (string n in orderedNames)
        {
            for (int i = 0; i < safe.childCount; i++)
            {
                var c = safe.GetChild(i);
                if (c.name == n)
                {
                    c.SetAsLastSibling();
                }
            }
        }
    }
}
