using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using System.Text;

public static class InspectQuaAndIcons
{
    public static string Go()
    {
        var sb = new StringBuilder();
        EditorSceneManager.OpenScene("Assets/Scenes/quascreen.unity", OpenSceneMode.Single);
        var safeArea = GameObject.Find("Canvas/SafeArea").transform;
        sb.AppendLine("SafeArea children order:");
        for (int i = 0; i < safeArea.childCount; i++)
        {
            var c = safeArea.GetChild(i) as RectTransform;
            sb.AppendLine($"  [{i}] {c.name}: pos={c.anchoredPosition}, size={c.sizeDelta}, min={c.anchorMin}, max={c.anchorMax}, offsetMin={c.offsetMin}, offsetMax={c.offsetMax}");
        }

        // Check Viewport & Mask
        var vp = GameObject.Find("Canvas/SafeArea/PackScrollView/Viewport");
        var vpImg = vp.GetComponent<Image>();
        var vpMask = vp.GetComponent<Mask>();
        sb.AppendLine($"Viewport: imgColor={vpImg.color}, showMaskGraphic={vpMask.showMaskGraphic}, sprite={(vpImg.sprite ? vpImg.sprite.name : "null")}");

        // Check ShopCatalog kbnPacks icon rects
        var db = GameDatabase.Instance;
        if (db != null && db.shopCatalog != null)
        {
            foreach (var p in db.shopCatalog.kbnPacks)
            {
                sb.AppendLine($"Pack {p.packId}: title={p.packTitle}, gold={p.goldAmount}, bonus={p.bonusGold}, price={p.priceLabel}, isHot={p.isHot}, icon={(p.icon ? p.icon.name + " " + p.icon.rect : "null")}");
            }
        }
        return sb.ToString();
    }
}
