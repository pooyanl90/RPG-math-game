using System.Collections.Generic;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// نمایش نام و سن بازیکن در «صفحه اطلاعات» (PlayerPage در منو/تب اطلاعات).
/// متن‌ها با فونت RooyinFree-Bold SDF و رنگ مشکی روی یک کارت سفید نوشته می‌شوند.
/// </summary>
public class PlayerInfoUi : MonoBehaviour
{
    [Tooltip("آبجکت PlayerPage در صحنه. اگر خالی باشد، برنامه خودش پیدایش می‌کند.")]
    public RectTransform playerPage;

    [Tooltip("فایل Assets/Font/RooyinFree-Bold SDF.asset را اینجا قرار بده.")]
    public TMP_FontAsset rooyinFont;

    private PlayerProfile profile;
    private RTLTextMeshPro nameValueText;
    private RTLTextMeshPro ageValueText;

    private readonly List<UnityEngine.Object> generatedAssets = new List<UnityEngine.Object>();

    private void Awake()
    {
        profile = GetComponent<PlayerProfile>();
        if (profile == null) profile = FindFirstObjectByType<PlayerProfile>();

        if (playerPage == null) playerPage = FindPlayerPage();
        if (rooyinFont == null) rooyinFont = FindRooyinFont();

        BuildUi();

        if (profile != null)
        {
            profile.OnProfileChanged += Refresh;
            Refresh();
        }
        else
        {
            Debug.LogError("PlayerInfoUi: کامپوننت PlayerProfile پیدا نشد.");
        }
    }

    private void Refresh()
    {
        if (nameValueText == null || ageValueText == null) return;

        if (profile != null && profile.HasProfile)
        {
            nameValueText.text = profile.PlayerName;
            ageValueText.text = profile.PlayerAge + " سال";
        }
        else
        {
            nameValueText.text = "-";
            ageValueText.text = "-";
        }
    }

    private void BuildUi()
    {
        if (playerPage == null)
        {
            Debug.LogWarning("PlayerInfoUi: آبجکت PlayerPage پیدا نشد؛ اطلاعاتی نمایش داده نمی‌شود.");
            return;
        }

        // سایه‌ی کارت
        GameObject shadowGo = CreateUiObject("PlayerCardShadow", playerPage,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -8f), new Vector2(640f, 460f));
        Image shadowImage = shadowGo.AddComponent<Image>();
        shadowImage.sprite = CreateRoundedSprite(640, 460, 36,
            Color.white, Color.white, Color.white);
        shadowImage.color = new Color(0f, 0f, 0f, 0.25f);
        shadowImage.raycastTarget = false;

        // کارت اصلی سفید با حاشیه‌ی نارنجی
        GameObject cardGo = CreateUiObject("PlayerCard", playerPage,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(640f, 460f));
        Image cardImage = cardGo.AddComponent<Image>();
        cardImage.sprite = CreateRoundedSprite(640, 460, 36,
            new Color(1f, 1f, 1f), new Color(0.92f, 0.92f, 0.92f),
            new Color(1f, 0.55f, 0.10f));
        cardImage.raycastTarget = false;

        Transform card = cardGo.transform;

        CreateText(card, "Title", "اطلاعات بازیکن",
            new Vector2(0f, 168f), new Vector2(520f, 64f),
            40f, new Color(0.08f, 0.08f, 0.08f));

        // خط جداکننده‌ی نارنجی زیر تیتر
        GameObject dividerGo = CreateUiObject("Divider", card,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 118f), new Vector2(420f, 8f));
        Image dividerImage = dividerGo.AddComponent<Image>();
        dividerImage.sprite = CreateRoundedSprite(420, 8, 4,
            new Color(1f, 0.55f, 0.10f), new Color(1f, 0.55f, 0.10f),
            new Color(1f, 0.55f, 0.10f));
        dividerImage.raycastTarget = false;

        CreateText(card, "NameLabel", "نام بازیکن",
            new Vector2(0f, 66f), new Vector2(520f, 40f),
            24f, new Color(0.35f, 0.35f, 0.35f));

        nameValueText = CreateText(card, "NameValue", "-",
            new Vector2(0f, 20f), new Vector2(560f, 54f),
            36f, new Color(0f, 0f, 0f));

        CreateText(card, "AgeLabel", "سن بازیکن",
            new Vector2(0f, -52f), new Vector2(520f, 40f),
            24f, new Color(0.35f, 0.35f, 0.35f));

        ageValueText = CreateText(card, "AgeValue", "-",
            new Vector2(0f, -98f), new Vector2(560f, 54f),
            36f, new Color(0f, 0f, 0f));
    }

    private RTLTextMeshPro CreateText(Transform parent, string objectName, string text,
        Vector2 anchoredPosition, Vector2 size, float fontSize, Color color)
    {
        GameObject go = CreateUiObject(objectName, parent,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            anchoredPosition, size);

        RTLTextMeshPro tmp = go.AddComponent<RTLTextMeshPro>();
        tmp.font = rooyinFont;
        tmp.text = text;
        tmp.alignment = TMPro.TextAlignmentOptions.Center;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.raycastTarget = false;
        return tmp;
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

    private RectTransform FindPlayerPage()
    {
        GameObject menu = GameObject.Find("Menu");
        if (menu != null)
        {
            Transform found = FindTransformByName(menu.transform, "PlayerPage");
            if (found != null) return found as RectTransform;
        }

        Canvas[] canvases = FindObjectsByType<Canvas>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Canvas canvas in canvases)
        {
            Transform found = FindTransformByName(canvas.transform, "PlayerPage");
            if (found != null) return found as RectTransform;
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

    private TMP_FontAsset FindRooyinFont()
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
        if (profile != null)
        {
            profile.OnProfileChanged -= Refresh;
        }

        foreach (UnityEngine.Object asset in generatedAssets)
        {
            if (asset != null) Destroy(asset);
        }
    }
}