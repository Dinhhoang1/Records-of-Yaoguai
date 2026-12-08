using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SetupStarterOnboarding
{
    public static string Go()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/mainscreen.unity", OpenSceneMode.Single);
        var panelSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/AssetChuan/khungvatpham.png");
        var slotFrameSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/AssetChuan/khungqua.png");
        var ticketSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/AssetChuan/ts_ft.png");
        var btnSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/AssetChuan/button sum.png");
        var uiFont = TMP_Settings.defaultFontAsset;

        Canvas canvas = null;
        MainScreenUI mainUi = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (canvas == null && root.GetComponent<Canvas>() != null) canvas = root.GetComponent<Canvas>();
            if (mainUi == null) mainUi = root.GetComponentInChildren<MainScreenUI>(true);
        }
        if (canvas == null || mainUi == null) return "ERR: Canvas or MainScreenUI not found on mainscreen.unity";

        var oldPopup = canvas.transform.Find("StarterOnboardingPopup");
        if (oldPopup != null) Object.DestroyImmediate(oldPopup.gameObject);

        // Full-screen dim blocker
        var popupGo = new GameObject("StarterOnboardingPopup", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var popupRt = popupGo.GetComponent<RectTransform>();
        popupRt.SetParent(canvas.transform, false);
        popupRt.SetAsLastSibling();
        popupRt.anchorMin = Vector2.zero;
        popupRt.anchorMax = Vector2.one;
        popupRt.offsetMin = Vector2.zero;
        popupRt.offsetMax = Vector2.zero;
        var dimImg = popupGo.GetComponent<Image>();
        dimImg.color = new Color(0.04f, 0.04f, 0.07f, 0.72f);
        dimImg.raycastTarget = true;

        // Main center box ("tầm đoạn giữa mainscreen")
        var boxGo = new GameObject("StarterBox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var boxRt = boxGo.GetComponent<RectTransform>();
        boxRt.SetParent(popupRt, false);
        boxRt.anchorMin = new Vector2(0.5f, 0.5f);
        boxRt.anchorMax = new Vector2(0.5f, 0.5f);
        boxRt.anchoredPosition = new Vector2(0f, 15f);
        boxRt.sizeDelta = new Vector2(880f, 750f);
        var boxImg = boxGo.GetComponent<Image>();
        boxImg.sprite = panelSprite;
        boxImg.color = Color.white;
        boxImg.preserveAspect = false;

        // Title
        CreateText(boxRt, "TitleText", uiFont, "Khởi Hành Yêu Giới", 44f, FontStyles.Bold,
            new Color(0.24f, 0.13f, 0.05f, 1f), new Vector2(0f, 290f), new Vector2(760f, 70f));

        // Name label
        CreateText(boxRt, "NameLabel", uiFont, "Nhập tên Yêu Sư của bạn", 30f, FontStyles.Bold,
            new Color(0.32f, 0.20f, 0.09f, 1f), new Vector2(0f, 206f), new Vector2(720f, 44f));

        // Name InputField
        var inputGo = new GameObject("NameInputField", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(TMP_InputField));
        var inputRt = inputGo.GetComponent<RectTransform>();
        inputRt.SetParent(boxRt, false);
        inputRt.anchorMin = new Vector2(0.5f, 0.5f);
        inputRt.anchorMax = new Vector2(0.5f, 0.5f);
        inputRt.anchoredPosition = new Vector2(0f, 134f);
        inputRt.sizeDelta = new Vector2(640f, 80f);
        var inputBg = inputGo.GetComponent<Image>();
        inputBg.color = new Color(0.97f, 0.95f, 0.90f, 1f);
        var inputOutline = inputGo.GetComponent<Outline>();
        inputOutline.effectColor = new Color(0.42f, 0.27f, 0.11f, 0.95f);
        inputOutline.effectDistance = new Vector2(3f, -3f);

        var textAreaGo = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
        var textAreaRt = textAreaGo.GetComponent<RectTransform>();
        textAreaRt.SetParent(inputRt, false);
        textAreaRt.anchorMin = Vector2.zero;
        textAreaRt.anchorMax = Vector2.one;
        textAreaRt.offsetMin = new Vector2(24f, 10f);
        textAreaRt.offsetMax = new Vector2(-24f, -10f);

        var placeholderTmp = CreateText(textAreaRt, "Placeholder", uiFont, "Nhập tên (tối đa 16 ký tự)...", 30f, FontStyles.Italic,
            new Color(0.52f, 0.46f, 0.38f, 0.85f), Vector2.zero, Vector2.zero, stretch: true);
        placeholderTmp.alignment = TextAlignmentOptions.Center;

        var valueTmp = CreateText(textAreaRt, "Text", uiFont, "", 34f, FontStyles.Bold,
            new Color(0.16f, 0.09f, 0.04f, 1f), Vector2.zero, Vector2.zero, stretch: true);
        valueTmp.alignment = TextAlignmentOptions.Center;

        var inputField = inputGo.GetComponent<TMP_InputField>();
        inputField.textViewport = textAreaRt;
        inputField.textComponent = valueTmp;
        inputField.placeholder = placeholderTmp;
        inputField.fontAsset = uiFont;
        inputField.pointSize = 34f;
        inputField.characterLimit = 16;
        inputField.contentType = TMP_InputField.ContentType.Standard;
        inputField.lineType = TMP_InputField.LineType.SingleLine;
        inputField.targetGraphic = inputBg;

        // Error hint text
        var errTmp = CreateText(boxRt, "ErrorText", uiFont, "", 24f, FontStyles.Bold,
            new Color(0.76f, 0.12f, 0.12f, 1f), new Vector2(0f, 70f), new Vector2(720f, 36f));

        // Gift Section Header
        CreateText(boxRt, "GiftTitle", uiFont, "Quà Khởi Đầu Tân Thủ", 30f, FontStyles.Bold,
            new Color(0.55f, 0.16f, 0.06f, 1f), new Vector2(0f, 22f), new Vector2(720f, 44f));

        // Starter Gift Slot (10 Vé Chiêu Yêu in crimson-gold frame)
        var slotGo = new GameObject("StarterGiftSlot", typeof(RectTransform));
        var slotRt = slotGo.GetComponent<RectTransform>();
        slotRt.SetParent(boxRt, false);
        slotRt.anchorMin = new Vector2(0.5f, 0.5f);
        slotRt.anchorMax = new Vector2(0.5f, 0.5f);
        slotRt.anchoredPosition = new Vector2(0f, -104f);
        slotRt.sizeDelta = new Vector2(200f, 196f);

        var frameGo = new GameObject("Frame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var frameRt = frameGo.GetComponent<RectTransform>();
        frameRt.SetParent(slotRt, false);
        frameRt.anchorMin = new Vector2(0.5f, 1f);
        frameRt.anchorMax = new Vector2(0.5f, 1f);
        frameRt.pivot = new Vector2(0.5f, 1f);
        frameRt.anchoredPosition = Vector2.zero;
        frameRt.sizeDelta = new Vector2(150f, 150f);
        var frameImg = frameGo.GetComponent<Image>();
        frameImg.sprite = slotFrameSprite;
        frameImg.color = Color.white;
        frameImg.preserveAspect = true;

        var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var iconRt = iconGo.GetComponent<RectTransform>();
        iconRt.SetParent(frameRt, false);
        iconRt.anchorMin = new Vector2(0.12f, 0.20f);
        iconRt.anchorMax = new Vector2(0.88f, 0.90f);
        iconRt.offsetMin = Vector2.zero;
        iconRt.offsetMax = Vector2.zero;
        var iconImg = iconGo.GetComponent<Image>();
        iconImg.sprite = ticketSprite;
        iconImg.preserveAspect = true;

        var amtTmp = CreateText(frameRt, "Amount", uiFont, "x10", 30f, FontStyles.Bold,
            Color.white, Vector2.zero, Vector2.zero, stretch: false);
        var amtRt = amtTmp.GetComponent<RectTransform>();
        amtRt.anchorMin = new Vector2(0f, 0f);
        amtRt.anchorMax = new Vector2(1f, 0.34f);
        amtRt.offsetMin = Vector2.zero;
        amtRt.offsetMax = Vector2.zero;
        amtTmp.outlineWidth = 0.28f;
        amtTmp.outlineColor = Color.black;

        var itemNameTmp = CreateText(slotRt, "ItemName", uiFont, "Vé Chiêu Yêu", 24f, FontStyles.Bold,
            new Color(0.22f, 0.14f, 0.06f, 1f), new Vector2(0f, -76f), new Vector2(220f, 40f));

        // Confirm Button
        var btnGo = new GameObject("ConfirmButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        var btnRt = btnGo.GetComponent<RectTransform>();
        btnRt.SetParent(boxRt, false);
        btnRt.anchorMin = new Vector2(0.5f, 0.5f);
        btnRt.anchorMax = new Vector2(0.5f, 0.5f);
        btnRt.anchoredPosition = new Vector2(0f, -282f);
        btnRt.sizeDelta = new Vector2(470f, 96f);
        var btnImg = btnGo.GetComponent<Image>();
        btnImg.sprite = btnSprite;
        btnImg.color = Color.white;
        var btnTmp = CreateText(btnRt, "Label", uiFont, "Nhận Quà & Vào Game", 26f, FontStyles.Bold,
            Color.white, Vector2.zero, Vector2.zero, stretch: true);
        btnTmp.outlineWidth = 0.26f;
        btnTmp.outlineColor = Color.black;

        popupGo.SetActive(false);

        var so = new SerializedObject(mainUi);
        so.FindProperty("starterOnboardingPopup").objectReferenceValue = popupGo;
        so.FindProperty("starterNameInput").objectReferenceValue = inputField;
        so.FindProperty("starterErrorText").objectReferenceValue = errTmp;
        so.FindProperty("starterConfirmButton").objectReferenceValue = btnGo.GetComponent<Button>();
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "OK: Built and wired StarterOnboardingPopup on mainscreen.unity.";
    }

    static TextMeshProUGUI CreateText(
        Transform parent,
        string name,
        TMP_FontAsset font,
        string content,
        float fontSize,
        FontStyles style,
        Color color,
        Vector2 pos,
        Vector2 size,
        bool stretch = false)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        if (stretch)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
        else
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        return tmp;
    }
}
