using System;
using System.Collections.Generic;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// دکمهٔ «شروع دوباره» در صفحه تنظیمات + پاپ‌آپ تأیید قبل از ری‌استارت.
/// این اسکریپت از روی دکمهٔ ذخیره (save button) یک کپی دقیق می‌سازد —
/// دقیقاً همان اسپرایت، اندازه (۳۰۰×۱۰۰)، فونت Rooyin و رنگ‌ها —
/// فقط متنش به «شروع دوباره» تغییر می‌کند و زیر دکمهٔ ذخیره قرار می‌گیرد.
/// با کلیک روی دکمه، اول یک پاپ‌آپ تأیید («مطمئنی؟») بالا می‌آید؛
/// فقط اگر بازیکن روی «بله، شروع کن» بزند، saveControler.RestartGame صدا زده می‌شود:
/// فایل saveData.json حذف می‌شود و صحنه از اول لود می‌گردد.
/// اگر روی «برگشت» بزند، پاپ‌آپ بسته می‌شود و هیچ اتفاقی نمی‌افتد.
/// </summary>
public class SettingsRestartButton : MonoBehaviour
{
    [Tooltip("صفحه تنظیمات (SettingsPage). اگر خالی باشد، برنامه خودش پیدایش می‌کند.")]
    public Transform settingsPage;

    [Tooltip("نام آبجکت دکمه ذخیره در صحنه.")]
    public string saveButtonName = "save button";

    [Tooltip("متن فارسی دکمه جدید.")]
    public string restartButtonText = "شروع دوباره";

    [Tooltip("فاصله عمودی مرکز دکمه جدید تا مرکز دکمه ذخیره. ارتفاع دکمه ۱۰۰ است، پس ۱۳۰ یعنی ۳۰ پیکسل فاصله بین دو دکمه.")]
    public float buttonSpacing = 130f;

    private saveControler saveController;
    private bool created;

    private GameObject confirmPopupRoot;
    private Transform settingsPageTransform;
    private TMP_FontAsset popupFont;

    private readonly List<UnityEngine.Object> generatedAssets = new List<UnityEngine.Object>();

    private void Awake()
    {
        CreateRestartButton();
    }

    private void Start()
    {
        // اگر در Awake دکمه ذخیره پیدا نشد (ترتیب اجرای اسکریپت‌ها)، یک بار دیگر در Start تلاش کن.
        if (!created) CreateRestartButton();
    }

    private void Update()
    {
        // اگر بازیکن منو را ببندد یا تب دیگری را انتخاب کند، پاپ‌آپ تأیید هم بسته شود
        // تا وسط بازی روی صفحه شناور نماند.
        if (confirmPopupRoot != null && confirmPopupRoot.activeSelf &&
            settingsPageTransform != null && !settingsPageTransform.gameObject.activeInHierarchy)
        {
            HideConfirmPopup();
        }
    }

    private void CreateRestartButton()
    {
        if (created) return;

        Transform saveButton = FindSaveButton();
        if (saveButton == null)
        {
            Debug.LogWarning("SettingsRestartButton: دکمه ذخیره (save button) در صحنه پیدا نشد.");
            return;
        }

        Transform parent = settingsPage != null ? settingsPage : saveButton.parent;
        settingsPageTransform = parent;

        // جلوگیری از ساخت دکمه تکراری (مثلاً اگر صحنه Scene دوباره لود شود)
        if (parent.Find("restart button") != null)
        {
            created = true;
            return;
        }

        // کپی دقیق از دکمه ذخیره: همان اسپرایت، رنگ‌ها، فونت و اندازه
        GameObject clone = Instantiate(saveButton.gameObject, parent);
        clone.name = "restart button";

        RectTransform cloneRect = clone.GetComponent<RectTransform>();
        RectTransform saveRect = saveButton.GetComponent<RectTransform>();
        cloneRect.anchoredPosition = new Vector2(saveRect.anchoredPosition.x,
            saveRect.anchoredPosition.y - buttonSpacing);
        cloneRect.sizeDelta = saveRect.sizeDelta;
        clone.SetActive(true);

        // تغییر متن دکمه کپی‌شده به فارسی + ذخیره فونت همان دکمه برای پاپ‌آپ تأیید
        RTLTextMeshPro rtlText = clone.GetComponentInChildren<RTLTextMeshPro>(true);
        if (rtlText != null)
        {
            rtlText.text = restartButtonText;
            popupFont = rtlText.font;
        }
        else
        {
            TMP_Text tmpText = clone.GetComponentInChildren<TMP_Text>(true);
            if (tmpText != null)
            {
                tmpText.text = restartButtonText;
                popupFont = tmpText.font;
            }
        }

        // رویداد کلیک دکمه ذخیره (SaveGame) را کامل حذف کن و به‌جایش نمایش پاپ‌آپ تأیید را وصل کن.
        // توجه: RemoveAllListeners رویدادهای ثابت Inspector را پاک نمی‌کند،
        // برای همین یک ButtonClickedEvent کاملاً جدید جایگزین می‌کنیم.
        Button button = clone.GetComponent<Button>();
        if (button != null)
        {
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(OnRestartClicked);
        }

        created = true;
        Debug.Log("SettingsRestartButton: دکمه «شروع دوباره» زیر دکمه ذخیره ساخته شد.");
    }

    /// <summary>کلیک روی دکمه «شروع دوباره»: اول پاپ‌آپ تأیید نشان داده می‌شود (هنوز هیچ چیزی پاک نشده است).</summary>
    private void OnRestartClicked()
    {
        ShowConfirmPopup();
    }

    /// <summary>کلیک روی «بله، شروع کن» داخل پاپ‌آپ: حالا واقعاً بازی از اول شروع می‌شود.</summary>
    private void OnConfirmRestartClicked()
    {
        HideConfirmPopup();

        if (saveController == null) saveController = FindFirstObjectByType<saveControler>();
        saveController?.RestartGame();
    }

    // ------------------------------------------------------------------
    // پاپ‌آپ تأیید
    // ------------------------------------------------------------------

    private void ShowConfirmPopup()
    {
        if (confirmPopupRoot == null) BuildConfirmPopup();
        if (confirmPopupRoot == null) return;

        // مطمئن شو پاپ‌آپ روی منوی تنظیمات (و بقیه UI) قرار می‌گیرد.
        confirmPopupRoot.transform.SetAsLastSibling();
        confirmPopupRoot.SetActive(true);
    }

    private void HideConfirmPopup()
    {
        if (confirmPopupRoot != null) confirmPopupRoot.SetActive(false);
    }

    private void BuildConfirmPopup()
    {
        if (confirmPopupRoot != null) return;
        if (popupFont == null) popupFont = FindPersianFont();

        Transform parent = FindUiCanvasTransform();

        // لایه‌ی تیره‌ی تمام‌صفحه (جلوی کلیک روی دکمه‌های پشت پاپ‌آپ را می‌گیرد)
        confirmPopupRoot = CreateUiObject("RestartConfirmPopupRoot", parent,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero);
        RectTransform rootRect = confirmPopupRoot.GetComponent<RectTransform>();
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        Image dimImage = confirmPopupRoot.AddComponent<Image>();
        dimImage.color = new Color(0f, 0f, 0f, 0.55f);
        dimImage.raycastTarget = true;

        // سایه + کارت سفید وسط صفحه
        GameObject shadowGo = CreateUiObject("ConfirmCardShadow", confirmPopupRoot.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -8f), new Vector2(560f, 360f));
        Image shadowImage = shadowGo.AddComponent<Image>();
        shadowImage.sprite = CreateRoundedSprite(560, 360, 36,
            Color.white, Color.white, Color.white);
        shadowImage.color = new Color(0f, 0f, 0f, 0.35f);
        shadowImage.raycastTarget = false;

        GameObject cardGo = CreateUiObject("ConfirmCard", confirmPopupRoot.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(560f, 360f));
        Image cardImage = cardGo.AddComponent<Image>();
        cardImage.sprite = CreateRoundedSprite(560, 360, 36,
            new Color(1f, 1f, 1f), new Color(0.92f, 0.92f, 0.92f),
            new Color(1f, 0.55f, 0.10f));
        cardImage.raycastTarget = false;

        Transform card = cardGo.transform;

        // دایره‌ی نارنجی هشدار با علامت «!»
        GameObject iconGo = CreateUiObject("WarningIcon", card,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 118f), new Vector2(68f, 68f));
        Image iconImage = iconGo.AddComponent<Image>();
        iconImage.sprite = CreateRoundedSprite(68, 68, 34,
            new Color(1f, 0.65f, 0.20f), new Color(1f, 0.50f, 0.05f),
            new Color(0.85f, 0.40f, 0.02f));
        iconImage.raycastTarget = false;

        CreatePopupText(iconGo.transform, "IconText", "!",
            new Vector2(0f, 2f), new Vector2(68f, 68f),
            38f, new Color(0.08f, 0.08f, 0.08f));

        CreatePopupText(card, "Title", "مطمئنی؟",
            new Vector2(0f, 56f), new Vector2(460f, 48f),
            34f, new Color(0.08f, 0.08f, 0.08f));

        CreatePopupText(card, "MessageLine1", "با شروع دوباره، ذخیرهٔ بازی پاک می‌شود",
            new Vector2(0f, 2f), new Vector2(480f, 34f),
            21f, new Color(0.35f, 0.35f, 0.35f), bold: false);

        CreatePopupText(card, "MessageLine2", "و بازی از اول شروع می‌شود.",
            new Vector2(0f, -34f), new Vector2(480f, 34f),
            21f, new Color(0.35f, 0.35f, 0.35f), bold: false);

        CreatePopupButton(card, "ConfirmButton", "بله، شروع کن",
            new Vector2(95f, -102f), new Vector2(230f, 60f), OnConfirmRestartClicked);

        CreatePopupButton(card, "CancelButton", "برگشت",
            new Vector2(-130f, -102f), new Vector2(160f, 60f), HideConfirmPopup, secondary: true);

        confirmPopupRoot.SetActive(false);
    }

    private RTLTextMeshPro CreatePopupText(Transform parent, string objectName, string text,
        Vector2 anchoredPosition, Vector2 size, float fontSize, Color color, bool bold = true)
    {
        GameObject go = CreateUiObject(objectName, parent,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            anchoredPosition, size);

        RTLTextMeshPro tmp = go.AddComponent<RTLTextMeshPro>();
        tmp.font = popupFont;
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

    private Button CreatePopupButton(Transform parent, string objectName, string text,
        Vector2 anchoredPosition, Vector2 size, Action onClick, bool secondary = false)
    {
        GameObject bgGo = CreateUiObject(objectName, parent,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            anchoredPosition, size);

        Image bgImage = bgGo.AddComponent<Image>();
        if (secondary)
        {
            bgImage.sprite = CreateRoundedSprite((int)size.x, (int)size.y, 20,
                new Color(0.96f, 0.96f, 0.96f), new Color(0.90f, 0.90f, 0.90f),
                new Color(0.75f, 0.75f, 0.75f));
        }
        else
        {
            bgImage.sprite = CreateRoundedSprite((int)size.x, (int)size.y, 20,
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
        label.font = popupFont;
        label.text = text;
        label.alignment = TMPro.TextAlignmentOptions.Center;
        label.fontSize = 24f;
        label.fontStyle = FontStyles.Bold;
        label.color = secondary ? new Color(0.35f, 0.35f, 0.35f) : Color.white;
        label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        label.raycastTarget = false;

        return button;
    }

    // ------------------------------------------------------------------
    // کمک‌کننده‌ها
    // ------------------------------------------------------------------

    private Transform FindSaveButton()
    {
        if (settingsPage != null)
        {
            Transform found = FindTransformByName(settingsPage, saveButtonName);
            if (found != null) return found;
        }

        // SettingsPage در شروع بازی غیرفعال است، پس جستجو باید آبجکت‌های غیرفعال را هم شامل شود.
        Canvas[] canvases = FindObjectsByType<Canvas>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (Canvas canvas in canvases)
        {
            Transform found = FindTransformByName(canvas.transform, saveButtonName);
            if (found != null) return found;
        }

        return null;
    }

    private static Transform FindTransformByName(Transform root, string targetName)
    {
        if (root.name == targetName) return root;

        foreach (Transform child in root)
        {
            Transform found = FindTransformByName(child, targetName);
            if (found != null) return found;
        }

        return null;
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

        var go = new GameObject("ConfirmPopupCanvas", typeof(RectTransform),
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas newCanvas = go.GetComponent<Canvas>();
        newCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        newCanvas.sortingOrder = 300;
        return go.transform;
    }

    private TMP_FontAsset FindPersianFont()
    {
        TMP_Text[] texts = FindObjectsByType<TMP_Text>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);

        TMP_FontAsset fallback = null;

        foreach (TMP_Text text in texts)
        {
            if (text == null || text.font == null) continue;
            if (fallback == null) fallback = text.font;
            if (text.font.name == "RooyinFree-Bold SDF") return text.font;
        }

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
    }
}