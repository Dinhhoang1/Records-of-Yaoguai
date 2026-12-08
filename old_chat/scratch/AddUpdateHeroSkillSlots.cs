using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class AddUpdateHeroSkillSlots
{
    public static string Execute()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "updatehero")
        {
            scene = EditorSceneManager.OpenScene("Assets/Scenes/updatehero.unity", OpenSceneMode.Single);
        }

        var safeArea = GameObject.Find("SafeArea")?.transform;
        if (safeArea == null) return "ERR: SafeArea not found";

        var equip = safeArea.Find("Equip") as RectTransform;
        if (equip == null) return "ERR: Equip not found";

        // Remove existing if re-running cleanly
        var existing = safeArea.Find("SkillSlots");
        if (existing != null)
        {
            Object.DestroyImmediate(existing.gameObject);
        }

        Sprite slotFrame = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/AssetChuan/kgungqua.png");
        if (slotFrame == null) return "ERR: kgungqua.png sprite not found";

        var containerGo = new GameObject("SkillSlots", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        var containerRt = containerGo.GetComponent<RectTransform>();
        containerRt.SetParent(safeArea, false);
        containerRt.SetSiblingIndex(equip.GetSiblingIndex());

        // Anchor horizontally stretched around vertical center, cleanly in the gap above Equip
        containerRt.anchorMin = new Vector2(0f, 0.5f);
        containerRt.anchorMax = new Vector2(1f, 0.5f);
        containerRt.pivot = new Vector2(0.5f, 0.5f);
        containerRt.anchoredPosition = new Vector2(0f, -32f);
        containerRt.sizeDelta = new Vector2(0f, 115f);

        var hlg = containerGo.GetComponent<HorizontalLayoutGroup>();
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.spacing = 36f;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        for (int i = 1; i <= 3; i++)
        {
            var slotGo = new GameObject($"SkillSlot_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            var slotRt = slotGo.GetComponent<RectTransform>();
            slotRt.SetParent(containerRt, false);
            slotRt.sizeDelta = new Vector2(110f, 110f);

            var frameImg = slotGo.GetComponent<Image>();
            frameImg.sprite = slotFrame;
            frameImg.color = Color.white;
            frameImg.preserveAspect = true;

            var btn = slotGo.GetComponent<Button>();
            btn.targetGraphic = frameImg;

            // Empty placeholder Icon child for assigning skill sprites later
            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.SetParent(slotRt, false);
            iconRt.anchorMin = new Vector2(0.12f, 0.12f);
            iconRt.anchorMax = new Vector2(0.88f, 0.88f);
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;

            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = null;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            iconImg.enabled = false;
        }

        // Report world corners of Equip vs SkillSlots to verify zero overlap
        Canvas.ForceUpdateCanvases();
        Vector3[] skillCorners = new Vector3[4];
        Vector3[] equipCorners = new Vector3[4];
        containerRt.GetWorldCorners(skillCorners);
        equip.GetWorldCorners(equipCorners);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        return $"OK: Added 3 empty SkillSlots above Equip | SkillY=[{skillCorners[0].y:F1},{skillCorners[1].y:F1}] EquipY=[{equipCorners[0].y:F1},{equipCorners[1].y:F1}]";
    }

    public static string DebugInspect()
    {
        var go = GameObject.Find("SkillSlots");
        if (go == null) return "NULL";
        var rt = go.GetComponent<RectTransform>();
        var c0 = go.transform.GetChild(0).GetComponent<RectTransform>();
        var img = go.transform.GetChild(0).GetComponent<Image>();
        var equip = go.transform.parent.Find("Equip") as RectTransform;
        var eqBtn = equip.GetChild(0).GetChild(0) as RectTransform;
        Vector3[] sc = new Vector3[4], ec = new Vector3[4], eb = new Vector3[4];
        c0.GetWorldCorners(sc);
        equip.GetWorldCorners(ec);
        eqBtn.GetWorldCorners(eb);
        UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        return $"c0WorldX=[{sc[0].x:F2},{sc[2].x:F2}] c0WorldY=[{sc[0].y:F2},{sc[1].y:F2}] eqBtnWorldX=[{eb[0].x:F2},{eb[2].x:F2}] eqBtnWorldY=[{eb[0].y:F2},{eb[1].y:F2}] c0ImgEn={img.enabled} c0Col={img.color} z={rt.position.z:F2} eqZ={equip.position.z:F2}";
    }
}
