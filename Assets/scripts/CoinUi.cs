using System.Collections;
using System.Collections.Generic;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// نمایشگر سکه در بالا-سمت راست صفحه (زیر Canvas اصلی UI ساخته می‌شود):
/// پنل سفید با حاشیه‌ی نارنجی، متن مشکی و آیکن نارنجی؛ به‌همراه متن شناور «+200» هنگام دریافت جایزه.
/// برای کار کردن کافی است این کامپوننت کنار CoinWallet روی یک آبجکت باشد.
/// </summary>
[RequireComponent(typeof(CoinWallet))]
public class CoinUi : MonoBehaviour
{
    private CoinWallet wallet;

    private RectTransform panelRect;
    private TextMeshProUGUI amountText;
    private TextMeshProUGUI rewardText;
    private RectTransform rewardRect;
    private Vector2 rewardBasePosition;

    private Coroutine popCoroutine;
    private Coroutine rewardCoroutine;
    private readonly List<Object> generatedAssets = new List<Object>();

    private void Awake()
    {
        wallet = GetComponent<CoinWallet>();
        if (wallet == null) wallet = FindFirstObjectByType<CoinWallet>();

        BuildUi();

        if (wallet != null)
        {
            wallet.OnCoinsChanged += HandleCoinsChanged;
            wallet.OnCoinsAdded += HandleCoinsAdded;
            HandleCoinsChanged(wallet.Coins);
        }
        else
        {
            Debug.LogError("CoinUi: کامپوننت CoinWallet پیدا نشد.");
        }
    }

    private void OnDestroy()
    {
        StopAllCoroutines();

        if (wallet != null)
        {
            wallet.OnCoinsChanged -= HandleCoinsChanged;
            wallet.OnCoinsAdded -= HandleCoinsAdded;
        }

        foreach (Object asset in generatedAssets)
        {
            if (asset != null) Destroy(asset);
        }
    }

    private void HandleCoinsChanged(int balance)
    {
        if (amountText != null)
        {
            amountText.text = balance.ToString();
        }
    }

    private void HandleCoinsAdded(int amount)
    {
        if (popCoroutine != null) StopCoroutine(popCoroutine);
        popCoroutine = StartCoroutine(PopAnimation());

        if (rewardText != null && rewardRect != null)
        {
            if (rewardCoroutine != null) StopCoroutine(rewardCoroutine);
            rewardCoroutine = StartCoroutine(ShowRewardAnimation(amount));
        }
    }

    // ------------------------------------------------------------------
    // ساخت سلسله‌ی UI (Panel / Coin Icon / Amount / Label)
    // ------------------------------------------------------------------

    private void BuildUi()
    {
        Transform parent = FindUiCanvasTransform();
        TMP_FontAsset font = FindPersianFont();

        // سایه‌ی زیر پنل
        GameObject shadowGo = CreateUiObject("CoinPanelShadow", parent,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-16f, -23f), new Vector2(252f, 58f));
        Image shadowImage = shadowGo.AddComponent<Image>();
        shadowImage.sprite = CreatePanelSprite(252, 58, 26,
            Color.white, Color.white, Color.white);
        shadowImage.color = new Color(0f, 0f, 0f, 0.25f);
        shadowImage.raycastTarget = false;

        // پنل اصلی بالا-سمت راست (سفید غالب، حاشیه نارنجی)
        GameObject panelGo = CreateUiObject("CoinPanel", parent,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-18f, -18f), new Vector2(252f, 58f));
        panelRect = panelGo.GetComponent<RectTransform>();

        Image panelImage = panelGo.AddComponent<Image>();
        panelImage.sprite = CreatePanelSprite(252, 58, 26,
            new Color(1f, 1f, 1f), new Color(0.88f, 0.88f, 0.88f),
            new Color(1f, 0.55f, 0.10f));
        panelImage.raycastTarget = false;

        // آیکن سکه (سمت راست پنل)
        GameObject iconGo = CreateUiObject("CoinIcon", panelGo.transform,
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-38f, 0f), new Vector2(44f, 44f));
        iconGo.GetComponent<RectTransform>().localEulerAngles = new Vector3(0f, 0f, -10f);
        Image iconImage = iconGo.AddComponent<Image>();
        iconImage.sprite = CreateCoinSprite(128);
        iconImage.raycastTarget = false;

        // موجودی فعلی (مشکی روی پنل سفید)
        GameObject amountGo = CreateUiObject("CoinAmount", panelGo.transform,
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(-68f, 0f), new Vector2(100f, 42f));
        amountText = amountGo.AddComponent<TextMeshProUGUI>();
        amountText.font = font;
        amountText.text = "0";
        amountText.alignment = TMPro.TextAlignmentOptions.Right;
        amountText.fontSize = 27f;
        amountText.fontStyle = FontStyles.Bold;
        amountText.color = new Color(0.08f, 0.08f, 0.08f);
        amountText.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        amountText.overflowMode = TextOverflowModes.Overflow;
        amountText.raycastTarget = false;

        // برچسب «سکه» (راست‌به‌چپ، نارنجی)
        GameObject labelGo = CreateUiObject("CoinLabel", panelGo.transform,
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-210f, 1f), new Vector2(64f, 42f));
        RTLTextMeshPro labelText = labelGo.AddComponent<RTLTextMeshPro>();
        labelText.font = font;
        labelText.text = "سکه";
        labelText.alignment = TMPro.TextAlignmentOptions.Center;
        labelText.fontSize = 21f;
        labelText.color = new Color(0.95f, 0.50f, 0.05f);
        labelText.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        labelText.raycastTarget = false;

        // متن شناور جایزه‌ی دریافتی (مثل +200) (نارنجی با دورخط مشکی)
        GameObject rewardGo = CreateUiObject("CoinRewardFloater", panelGo.transform,
            new Vector2(0.72f, 0f), new Vector2(0.72f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, -8f), new Vector2(140f, 36f));
        rewardRect = rewardGo.GetComponent<RectTransform>();
        rewardBasePosition = rewardRect.anchoredPosition;

        rewardText = rewardGo.AddComponent<TextMeshProUGUI>();
        rewardText.font = font;
        rewardText.text = "+200";
        rewardText.alignment = TMPro.TextAlignmentOptions.Center;
        rewardText.fontSize = 24f;
        rewardText.fontStyle = FontStyles.Bold;
        rewardText.color = new Color(1f, 0.55f, 0.08f, 0f);
        rewardText.outlineWidth = 0.20f;
        rewardText.outlineColor = new Color(0.08f, 0.08f, 0.08f, 1f);
        rewardText.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        rewardText.raycastTarget = false;
        rewardGo.SetActive(false);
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

        // اگر هیچ Canvasـی در صحنه نبود، یک Canvas جدید برای سکه بساز.
        var go = new GameObject("CoinCanvas", typeof(RectTransform),
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas newCanvas = go.GetComponent<Canvas>();
        newCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        newCanvas.sortingOrder = 100;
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

            string content = text.text ?? string.Empty;
            foreach (char ch in content)
            {
                if (ch >= '\u0600' && ch <= '\u06FF') return text.font;
            }
        }

        return fallback != null ? fallback : TMP_Settings.defaultFontAsset;
    }

    // ------------------------------------------------------------------
    // انیمیشن‌ها
    // ------------------------------------------------------------------

    private IEnumerator PopAnimation()
    {
        if (panelRect == null) yield break;

        float elapsed = 0f;
        const float duration = 0.28f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(elapsed / duration);
            float scale = 1f + 0.16f * (1f - k) * (1f - k);
            panelRect.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }

        panelRect.localScale = Vector3.one;
    }

    private IEnumerator ShowRewardAnimation(int amount)
    {
        rewardText.text = "+" + amount;
        rewardRect.gameObject.SetActive(true);

        float elapsed = 0f;
        const float duration = 0.95f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(elapsed / duration);

            float y = Mathf.Lerp(rewardBasePosition.y, rewardBasePosition.y + 36f, k);
            rewardRect.anchoredPosition = new Vector2(rewardBasePosition.x, y);

            float alpha = k < 0.55f ? 1f : 1f - (k - 0.55f) / 0.45f;
            Color color = rewardText.color;
            color.a = Mathf.Clamp01(alpha);
            rewardText.color = color;

            yield return null;
        }

        rewardRect.anchoredPosition = rewardBasePosition;
        rewardRect.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------
    // اسپریت‌های ساخته‌شده با کد (بدون نیاز به فایل خارجی)
    // ------------------------------------------------------------------

    private Sprite CreatePanelSprite(int width, int height, int radius,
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

    private Sprite CreateCoinSprite(int size)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        float radius = size * 0.47f;
        Vector2 center = new Vector2((size - 1) / 2f, (size - 1) / 2f);
        Vector2 highlightCenter = center + new Vector2(-radius * 0.35f, radius * 0.38f);

        Color rimColor = new Color(0.25f, 0.13f, 0.02f);
        Color faceTop = new Color(1f, 0.75f, 0.30f);
        Color faceBottom = new Color(1f, 0.52f, 0.06f);
        Color ringColor = new Color(0.10f, 0.07f, 0.03f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x, y) - center;
                float d = p.magnitude / radius;

                float alpha = Mathf.Clamp01(1f - (d - 0.98f) * 8f);
                if (alpha <= 0f)
                {
                    texture.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
                    continue;
                }

                Color color = Color.Lerp(faceBottom, faceTop, (y / (float)size) * 0.6f + 0.2f);
                if (d > 0.86f) color = rimColor;
                if (Mathf.Abs(d - 0.68f) < 0.035f) color = ringColor;

                // برق روی سکه
                Vector2 hp = new Vector2(x, y) - highlightCenter;
                float ellipse = (hp.x * hp.x) / (radius * radius * 0.16f)
                              + (hp.y * hp.y) / (radius * radius * 0.07f);
                if (ellipse < 1f)
                {
                    color = Color.Lerp(color, Color.white, (1f - ellipse) * 0.35f);
                }

                color.a = alpha;
                texture.SetPixel(x, y, color);
            }
        }

        texture.Apply();
        generatedAssets.Add(texture);

        Sprite sprite = Sprite.Create(texture,
            new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        generatedAssets.Add(sprite);
        return sprite;
    }
}