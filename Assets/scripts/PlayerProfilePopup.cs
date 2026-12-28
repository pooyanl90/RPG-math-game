using System;
using System.Collections.Generic;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// پاپ‌آپ اولین ورود بازیکن (دو قدم: ۱- نام، ۲- سن).
/// توسط saveControler فقط وقتی پروفایل ذخیره‌شده‌ای وجود نداشته باشد نمایش داده می‌شود.
/// بعد از تایید، پروفایل را ثبت و بلافاصله در فایل سیو ذخیره می‌کند.
/// </summary>
public class PlayerProfilePopup : MonoBehaviour
{
    public static PlayerProfilePopup Instance { get; private set; }

    private GameObject popupRoot;
    private GameObject nameStep;
    private GameObject ageStep;

    private TMP_InputField nameInput;
    private TMP_InputField ageInput;
    private TMP_Text nameErrorText;
    private TMP_Text ageErrorText;

    private saveControler saveController;
    private TMP_FontAsset font;

    private readonly List<UnityEngine.Object> generatedAssets = new List<UnityEngine.Object>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        font = FindRooyinOrPersianFont();
        BuildUi();
        popupRoot.SetActive(false);
    }

    /// <summary>
    /// نمایش پاپ‌آپ برای بازیکنی که هنوز پروفایل ندارد.
    /// توسط saveControler بعد از Load صدا زده می‌شود.
    /// </summary>
    public void ShowFirstTimePopup()
    {
        if (PlayerProfile.Instance != null && PlayerProfile.Instance.HasProfile) return;
        if (popupRoot == null) BuildUi();

        nameInput.text = string.Empty;
        ageInput.text = string.Empty;
        HideError(nameErrorText);
        HideError(ageErrorText);

        nameStep.SetActive(true);
        ageStep.SetActive(false);
        popupRoot.SetActive(true);

        PuaseController.SetPuase(true);
        nameInput.ActivateInputField();
    }

    private void OnContinueClicked()
    {
        string playerName = nameInput.text.Trim();
        if (string.IsNullOrWhiteSpace(playerName))
        {
            ShowError(nameErrorText, "لطفاً نامت را بنویس");
            nameInput.ActivateInputField();
            return;
        }

        HideError(nameErrorText);
        nameStep.SetActive(false);
        ageStep.SetActive(true);
        ageInput.ActivateInputField();
    }

    private void OnBackClicked()
    {
        ageStep.SetActive(false);
        nameStep.SetActive(true);
        nameInput.ActivateInputField();
    }

    private void OnConfirmClicked()
    {
        string playerName = nameInput.text.Trim();
        if (string.IsNullOrWhiteSpace(playerName))
        {
            OnBackClicked();
            return;
        }

        // اعداد فارسی/عربی (مثل ۱۲) را به عدد لاتین تبدیل کن تا TryParse درست کار کند.
        string ageText = ageInput.text.Trim();
        var ageBuilder = new System.Text.StringBuilder();
        foreach (char ch in ageText)
        {
            if (ch >= '\u06F0' && ch <= '\u06F9') ageBuilder.Append((char)('0' + (ch - '\u06F0')));
            else if (ch >= '\u0660' && ch <= '\u0669') ageBuilder.Append((char)('0' + (ch - '\u0660')));
            else ageBuilder.Append(ch);
        }

        if (!int.TryParse(ageBuilder.ToString(), out int playerAge) || playerAge < 1 || playerAge > 120)
        {
            ShowError(ageErrorText, "سن را به‌صورت عدد وارد کن (بین ۱ تا ۱۲۰)");
            ageInput.ActivateInputField();
            return;
        }

        PlayerProfile.Instance?.SetProfile(playerName, playerAge);

        // پروفایل همان لحظه ذخیره می‌شود تا اگر بازیکن بدون زدن دکمه‌ی Save منو
        // بازی را ببندد، دفعه‌ی بعد دوباره از او پرسیده نشود.
        if (saveController == null) saveController = FindFirstObjectByType<saveControler>();
        saveController?.SaveGame();

        popupRoot.SetActive(false);
        PuaseController.SetPuase(false);

        Debug.Log($"Player profile created: {playerName} ({playerAge} years old)");
    }

    private static void ShowError(TMP_Text errorText, string message)
    {
        if (errorText == null) return;
        errorText.text = message;
        errorText.gameObject.SetActive(true);
    }

    private static void HideError(TMP_Text errorText)
    {
        if (errorText == null) return;
        errorText.text = string.Empty;
        errorText.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------
    // ساخت UI پاپ‌آپ
    // ------------------------------------------------------------------

    private void BuildUi()
    {
        Transform parent = FindUiCanvasTransform();

        // لایه‌ی تیره‌ی تمام‌صفحه (جلوی کلیک روی دنیای بازی را می‌گیرد)
        popupRoot = CreateUiObject("PlayerProfilePopupRoot", parent,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero);
        RectTransform rootRect = popupRoot.GetComponent<RectTransform>();
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        Image dimImage = popupRoot.AddComponent<Image>();
        dimImage.color = new Color(0f, 0f, 0f, 0.55f);
        dimImage.raycastTarget = true;

        // سایه + کارت سفید وسط صفحه
        GameObject shadowGo = CreateUiObject("ProfileCardShadow", popupRoot.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -8f), new Vector2(540f, 380f));
        Image shadowImage = shadowGo.AddComponent<Image>();
        shadowImage.sprite = CreateRoundedSprite(540, 380, 36,
            Color.white, Color.white, Color.white);
        shadowImage.color = new Color(0f, 0f, 0f, 0.35f);
        shadowImage.raycastTarget = false;

        GameObject cardGo = CreateUiObject("ProfileCard", popupRoot.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(540f, 380f));
        Image cardImage = cardGo.AddComponent<Image>();
        cardImage.sprite = CreateRoundedSprite(540, 380, 36,
            new Color(1f, 1f, 1f), new Color(0.92f, 0.92f, 0.92f),
            new Color(1f, 0.55f, 0.10f));
        cardImage.raycastTarget = false;

        BuildNameStep(cardGo.transform);
        BuildAgeStep(cardGo.transform);
    }

    private void BuildNameStep(Transform card)
    {
        nameStep = CreateUiObject("NameStep", card,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero);
        RectTransform stepRect = nameStep.GetComponent<RectTransform>();
        stepRect.offsetMin = Vector2.zero;
        stepRect.offsetMax = Vector2.zero;

        CreateText(nameStep.transform, "StepLabel", "قدم ۱ از ۲",
            new Vector2(0.5f, 0.5f), new Vector2(0f, 152f), new Vector2(200f, 30f),
            16f, new Color(0.55f, 0.55f, 0.55f));

        CreateText(nameStep.transform, "Title", "به بازی خوش آمدی",
            new Vector2(0.5f, 0.5f), new Vector2(0f, 108f), new Vector2(460f, 62f),
            36f, new Color(0.08f, 0.08f, 0.08f));

        CreateText(nameStep.transform, "Subtitle", "برای شروع، نامت را بنویس",
            new Vector2(0.5f, 0.5f), new Vector2(0f, 58f), new Vector2(460f, 40f),
            22f, new Color(0.35f, 0.35f, 0.35f));

        nameInput = CreateInputField(nameStep.transform, "NameInput", "نام تو...",
            TMP_InputField.ContentType.Standard, 24, new Vector2(0f, 0f));

        nameErrorText = CreateText(nameStep.transform, "NameError", string.Empty,
            new Vector2(0.5f, 0.5f), new Vector2(0f, -56f), new Vector2(460f, 34f),
            19f, new Color(0.85f, 0.15f, 0.15f));
        nameErrorText.gameObject.SetActive(false);

        CreateButton(nameStep.transform, "ContinueButton", "ادامه",
            new Vector2(0f, -122f), new Vector2(240f, 62f), OnContinueClicked);
    }

    private void BuildAgeStep(Transform card)
    {
        ageStep = CreateUiObject("AgeStep", card,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero);
        RectTransform stepRect = ageStep.GetComponent<RectTransform>();
        stepRect.offsetMin = Vector2.zero;
        stepRect.offsetMax = Vector2.zero;

        CreateText(ageStep.transform, "StepLabel", "قدم ۲ از ۲",
            new Vector2(0.5f, 0.5f), new Vector2(0f, 152f), new Vector2(200f, 30f),
            16f, new Color(0.55f, 0.55f, 0.55f));

        CreateText(ageStep.transform, "Title", "چند سالته؟",
            new Vector2(0.5f, 0.5f), new Vector2(0f, 108f), new Vector2(460f, 62f),
            36f, new Color(0.08f, 0.08f, 0.08f));

        CreateText(ageStep.transform, "Subtitle", "سنت را به‌صورت عدد بنویس",
            new Vector2(0.5f, 0.5f), new Vector2(0f, 58f), new Vector2(460f, 40f),
            22f, new Color(0.35f, 0.35f, 0.35f));

        ageInput = CreateInputField(ageStep.transform, "AgeInput", "سن تو...",
            TMP_InputField.ContentType.IntegerNumber, 3, new Vector2(0f, 0f));

        ageErrorText = CreateText(ageStep.transform, "AgeError", string.Empty,
            new Vector2(0.5f, 0.5f), new Vector2(0f, -56f), new Vector2(460f, 34f),
            19f, new Color(0.85f, 0.15f, 0.15f));
        ageErrorText.gameObject.SetActive(false);

        CreateButton(ageStep.transform, "ConfirmButton", "شروع بازی",
            new Vector2(40f, -122f), new Vector2(240f, 62f), OnConfirmClicked);

        CreateButton(ageStep.transform, "BackButton", "برگشت",
            new Vector2(-170f, -122f), new Vector2(120f, 62f), OnBackClicked, secondary: true);
    }

    private RTLTextMeshPro CreateText(Transform parent, string objectName, string text,
        Vector2 anchor, Vector2 anchoredPosition, Vector2 size,
        float fontSize, Color color, bool bold = true)
    {
        GameObject go = CreateUiObject(objectName, parent,
            anchor, anchor, new Vector2(0.5f, 0.5f), anchoredPosition, size);

        RTLTextMeshPro tmp = go.AddComponent<RTLTextMeshPro>();
        tmp.font = font;
        tmp.text = text;
        tmp.alignment = TMPro.TextAlignmentOptions.Center;
        tmp.fontSize = fontSize;
        if (bold) tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.raycastTarget = false;
        return tmp;
    }

    private TMP_InputField CreateInputField(Transform parent, string objectName, string placeholderText,
        TMP_InputField.ContentType contentType, int characterLimit, Vector2 anchoredPosition)
    {
        GameObject bgGo = CreateUiObject(objectName, parent,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            anchoredPosition, new Vector2(420f, 64f));

        Image bgImage = bgGo.AddComponent<Image>();
        bgImage.sprite = CreateRoundedSprite(420, 64, 20,
            new Color(1f, 0.98f, 0.94f), new Color(0.94f, 0.90f, 0.84f),
            new Color(1f, 0.55f, 0.10f));

        TMP_InputField input = bgGo.AddComponent<TMP_InputField>();

        GameObject textGo = CreateUiObject("Text", bgGo.transform,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        RectTransform textRect = textGo.GetComponent<RectTransform>();
        textRect.offsetMin = new Vector2(18f, 4f);
        textRect.offsetMax = new Vector2(-18f, -4f);
        RTLTextMeshPro textComponent = textGo.AddComponent<RTLTextMeshPro>();
        textComponent.font = font;
        textComponent.fontSize = 26f;
        textComponent.color = new Color(0.08f, 0.08f, 0.08f);
        textComponent.alignment = TMPro.TextAlignmentOptions.Right;
        textComponent.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        textComponent.raycastTarget = false;

        GameObject placeholderGo = CreateUiObject("Placeholder", bgGo.transform,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        RectTransform placeholderRect = placeholderGo.GetComponent<RectTransform>();
        placeholderRect.offsetMin = new Vector2(18f, 4f);
        placeholderRect.offsetMax = new Vector2(-18f, -4f);
        RTLTextMeshPro placeholder = placeholderGo.AddComponent<RTLTextMeshPro>();
        placeholder.font = font;
        placeholder.text = placeholderText;
        placeholder.fontSize = 24f;
        placeholder.color = new Color(0.55f, 0.55f, 0.55f);
        placeholder.alignment = TMPro.TextAlignmentOptions.Right;
        placeholder.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        placeholder.raycastTarget = false;

        input.textComponent = textComponent;
        input.placeholder = placeholder;
        input.contentType = contentType;
        input.characterLimit = characterLimit;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.shouldHideMobileInput = false;
        return input;
    }

    private Button CreateButton(Transform parent, string objectName, string text,
        Vector2 anchoredPosition, Vector2 size, Action onClick, bool secondary = false)
    {
        GameObject bgGo = CreateUiObject(objectName, parent,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            anchoredPosition, size);

        Image bgImage = bgGo.AddComponent<Image>();
        if (secondary)
        {
            bgImage.sprite = CreateRoundedSprite(120, 62, 20,
                new Color(0.96f, 0.96f, 0.96f), new Color(0.90f, 0.90f, 0.90f),
                new Color(0.75f, 0.75f, 0.75f));
        }
        else
        {
            bgImage.sprite = CreateRoundedSprite(240, 62, 20,
                new Color(1f, 0.65f, 0.20f), new Color(1f, 0.50f, 0.05f),
                new Color(0.85f, 0.40f, 0.02f));
        }

        Button button = bgGo.AddComponent<Button>();
        button.targetGraphic = bgImage;
        button.onClick.AddListener(() => onClick.Invoke());

        GameObject textGo = CreateUiObject("Text", bgGo.transform,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        RectTransform textRect = textGo.GetComponent<RectTransform>();
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        RTLTextMeshPro label = textGo.AddComponent<RTLTextMeshPro>();
        label.font = font;
        label.text = text;
        label.alignment = TMPro.TextAlignmentOptions.Center;
        label.fontSize = 26f;
        label.fontStyle = FontStyles.Bold;
        label.color = secondary ? new Color(0.35f, 0.35f, 0.35f) : Color.white;
        label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        label.raycastTarget = false;

        return button;
    }

    // ------------------------------------------------------------------
    // کمک‌کننده‌ها
    // ------------------------------------------------------------------

    private static GameObject CreateUiObject(string objectName, Transform parent,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        var go = new GameObject(objectName, typeof(RectTransform));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;
        return go;
    }

    private Transform FindUiCanvasTransform()
    {
        Canvas fallback = null;
        Canvas[] canvases = FindObjectsByType<Canvas>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (Canvas canvas in canvases)
        {
            if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            if (canvas.gameObject.name == "UI") return canvas.transform;
            if (fallback == null) fallback = canvas;
        }

        if (fallback != null) return fallback.transform;

        var go = new GameObject("ProfileCanvas", typeof(RectTransform),
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas newCanvas = go.GetComponent<Canvas>();
        newCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        newCanvas.sortingOrder = 200;
        return go.transform;
    }

    private TMP_FontAsset FindRooyinOrPersianFont()
    {
        TMP_Text[] texts = FindObjectsByType<TMP_Text>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);

        TMP_FontAsset fallback = null;

        foreach (TMP_Text text in texts)
        {
            if (text == null || text.font == null) continue;
            if (fallback == null) fallback = text.font;

            if (text.font.name == "RooyinFree-Bold SDF") return text.font;

            string content = text.text ?? string.Empty;
            foreach (char ch in content)
            {
                if (ch >= '\u0600' && ch <= '\u06FF' && fallback == text.font) break;
            }
        }

        // اگر Rooyin در صحنه استفاده نشده بود، اولین فونت فارسی پیدا شده را نگه دار.
        foreach (TMP_Text text in texts)
        {
            if (text == null || text.font == null) continue;
            string content = text.text ?? string.Empty;
            foreach (char ch in content)
            {
                if (ch >= '\u0600' && ch <= '\u06FF') return text.font;
            }
        }

        return fallback != null ? fallback : TMP_Settings.defaultFontAsset;
    }

    private Sprite CreateRoundedSprite(int width, int height, int radius,
        Color topColor, Color bottomColor, Color borderColor)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        Vector2 half = new Vector2(width / 2f - radius, height / 2f - radius);
        Vector2 center = new Vector2((width - 1) / 2f, (height - 1) / 2f);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector2 p = new Vector2(x, y) - center;
                Vector2 q = new Vector2(
                    Mathf.Abs(p.x) - half.x,
                    Mathf.Abs(p.y) - half.y);

                float dist = Vector2.Max(q, Vector2.zero).magnitude
                             + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;

                float alpha = Mathf.Clamp01(-dist + 0.5f);
                Color color = Color.Lerp(bottomColor, topColor, (float)y / (height - 1));
                if (dist > -3f) color = borderColor;
                color.a *= alpha;

                texture.SetPixel(x, y, color);
            }
        }

        texture.Apply();
        generatedAssets.Add(texture);

        Sprite sprite = Sprite.Create(texture,
            new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        generatedAssets.Add(sprite);
        return sprite;
    }

    private void OnDestroy()
    {
        foreach (UnityEngine.Object asset in generatedAssets)
        {
            if (asset != null) Destroy(asset);
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }
}