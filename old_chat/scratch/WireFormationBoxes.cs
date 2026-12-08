using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class WireFormationBoxes
{
    public static string Go()
    {
        foreach (var scName in new[] { "heroscreen", "dogiamscreen" })
        {
            var sc = EditorSceneManager.OpenScene($"Assets/Scenes/{scName}.unity", OpenSceneMode.Single);
            var hs = GameObject.Find("Canvas/SafeArea/HeroStorage");
            if (hs != null && hs.transform is RectTransform hsRt)
            {
                hsRt.anchorMin = new Vector2(0f, 0f);
                hsRt.anchorMax = new Vector2(1f, 0f);
                hsRt.pivot = new Vector2(0.5f, 0f);
                hsRt.offsetMin = new Vector2(0f, 264f);
                hsRt.offsetMax = new Vector2(0f, 1004f);
                EditorUtility.SetDirty(hsRt);

                var svTf = hs.transform.Find("Scroll View");
                if (svTf is RectTransform svRt)
                {
                    svRt.anchorMin = Vector2.zero;
                    svRt.anchorMax = Vector2.one;
                    svRt.offsetMin = new Vector2(18f, 6f);
                    svRt.offsetMax = new Vector2(-18f, -6f);
                    EditorUtility.SetDirty(svRt);

                    var vpTf = svTf.Find("Viewport");
                    if (vpTf is RectTransform vpRt)
                    {
                        vpRt.anchorMin = Vector2.zero;
                        vpRt.anchorMax = Vector2.one;
                        vpRt.offsetMin = new Vector2(32f, 40f);
                        vpRt.offsetMax = new Vector2(-32f, -40f);

                        var mask = vpTf.GetComponent<Mask>();
                        if (mask != null) mask.enabled = false;
                        var img = vpTf.GetComponent<Image>();
                        if (img != null) img.enabled = false;
                        if (vpTf.GetComponent<RectMask2D>() == null)
                        {
                            vpTf.gameObject.AddComponent<RectMask2D>();
                        }
                        EditorUtility.SetDirty(vpRt);
                    }
                }

                var stor = hs.transform.Find("Scroll View/Viewport/Content/HeroStor");
                if (stor != null)
                {
                    var grid = stor.GetComponent<GridLayoutGroup>();
                    if (grid != null)
                    {
                        grid.cellSize = new Vector2(214f, 260f);
                        grid.spacing = new Vector2(18f, 18f);
                        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                        grid.constraintCount = 4;
                        grid.childAlignment = TextAnchor.UpperCenter;
                        EditorUtility.SetDirty(grid);
                    }
                }

                var content = hs.transform.Find("Scroll View/Viewport/Content");
                if (content != null)
                {
                    var vlg = content.GetComponent<VerticalLayoutGroup>();
                    if (vlg != null)
                    {
                        vlg.padding = new RectOffset(12, 12, 14, 14);
                        vlg.childAlignment = TextAnchor.UpperCenter;
                        EditorUtility.SetDirty(vlg);
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(sc);
            EditorSceneManager.SaveScene(sc);
        }
        return "OK: Updated HeroStorage & Viewport RectMask2D in heroscreen & dogiamscreen";
    }
}
