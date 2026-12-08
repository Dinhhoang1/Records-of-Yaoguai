using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class DiagnoseEquipClicks
{
    public static async Task<string> Check()
    {
        if (!Application.isPlaying) return "ERR: Not in Play Mode";
        SceneManager.LoadScene("updatehero");
        float w = 0f;
        while (SceneManager.GetActiveScene().name != "updatehero" && w < 4f)
        {
            await Task.Delay(100);
            w += 0.1f;
        }
        await Task.Delay(300);

        var equipSlot = GameObject.Find("SafeArea/Equip/EquipmentSlot")?.transform;
        if (equipSlot == null) return "ERR: EquipmentSlot missing";

        var sb = new System.Text.StringBuilder();
        var es = EventSystem.current;
        for (int i = 0; i < equipSlot.childCount; i++)
        {
            var rt = equipSlot.GetChild(i) as RectTransform;
            var btn = rt.GetComponent<Button>();
            Vector3[] corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            Vector2 centerWorld = (corners[0] + corners[2]) * 0.5f;
            Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(Camera.main, centerWorld);

            string topHit = "NONE";
            if (es != null)
            {
                var ped = new PointerEventData(es) { position = screenPos };
                var results = new List<RaycastResult>();
                es.RaycastAll(ped, results);
                if (results.Count > 0) topHit = $"{results[0].gameObject.name} (parent={results[0].gameObject.transform.parent?.name})";
            }

            sb.AppendLine($"Child[{i}] {rt.name}: listeners={btn?.onClick.GetPersistentEventCount()}, size={rt.rect.size}, screenPos={screenPos}, topRaycastHit={topHit}");
        }

        // Also check UpdateHeroUI.buttons array
        var uh = Object.FindAnyObjectByType<UpdateHeroUI>();
        sb.AppendLine($"UpdateHeroUI found={uh != null}");
        return sb.ToString();
    }
}
