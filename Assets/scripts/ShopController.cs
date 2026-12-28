using System;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// کنترلر فروشگاه بازی (تب «فروشگاه» در منوی Tab).
/// بازیکن می‌تواند با سکه‌هایی که از مراحل قبل به دست آورده، کمان را به قیمت ۴۰۰۰ سکه بخرد.
/// اگر فیلدهای UI در Inspector خالی باشند، صفحه و دکمه تب فروشگاه به صورت خودکار به tabControler اضافه می‌شوند.
/// </summary>
public class ShopController : MonoBehaviour
{
    public static ShopController Instance { get; private set; }

    [Header("تنظیمات کمان")]
    [Tooltip("قیمت خرید کمان در فروشگاه (سکه).")]
    public int bowPrice = 4000;

    [Tooltip("اسپرایت کمان (Assets/Sprites/Generated/bow.png).")]
    public Sprite bowSprite;

    [Header("فونت قابل تغییر (SDF)")]
    [Tooltip("اگر ست شود، متن‌های فروشگاه از این فونت SDF استفاده می‌کنند.")]
    public TMP_FontAsset customSdfFont;

    [Header("ارجاع‌های اختیاری UI (در صورت خالی بودن خودکار ساخته می‌شوند)")]
    public tabControler tabController;
    public GameObject shopPage;
    public Button buyBowButton;
    public RTLTextMeshPro buyBowButtonText;
    public RTLTextMeshPro coinsLabelText;
    public RTLTextMeshPro statusText;

    public bool HasBow { get; private set; }
    public event Action OnBowPurchased;

    private CoinWallet coinWallet;
    private TMP_FontAsset activeFont;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        coinWallet = CoinWallet.Instance != null
            ? CoinWallet.Instance
            : FindFirstObjectByType<CoinWallet>();

        if (coinWallet != null)
        {
            coinWallet.OnCoinsChanged += OnCoinsChanged;
        }

        if (tabController == null)
        {
            tabController = FindFirstObjectByType<tabControler>();
        }

        activeFont = customSdfFont != null ? customSdfFont : FindFallbackFont();

        if (shopPage == null)
        {
            BuildShopTabAndPage();
        }
        else if (buyBowButton != null)
        {
            buyBowButton.onClick.RemoveListener(OnBuyBowClicked);
            buyBowButton.onClick.AddListener(OnBuyBowClicked);
        }

        RefreshShopUi();
    }

    private void OnDestroy()
    {
        if (coinWallet != null)
        {
            coinWallet.OnCoinsChanged -= OnCoinsChanged;
        }
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void OnCoinsChanged(int _)
    {
        RefreshShopUi();
    }

    public void RestoreShopState(bool hasBow)
    {
        HasBow = hasBow;
        RefreshShopUi();
    }

    public bool TryBuyBow()
    {
        if (HasBow)
        {
            SetStatus("کمان را قبلاً خریده‌ای!", false);
            return false;
        }

        if (coinWallet == null)
        {
            coinWallet = CoinWallet.Instance != null
                ? CoinWallet.Instance
                : FindFirstObjectByType<CoinWallet>();
        }

        if (coinWallet == null || !coinWallet.TrySpendCoins(bowPrice))
        {
            SetStatus($"سکهٔ کافی نداری! برای خرید کمان {bowPrice} سکه لازم است.", false);
            return false;
        }

        HasBow = true;
        SetStatus("کمان خریداری شد! با کلید F به سمت کلاغ روی آنتن شلیک کن.", true);
        RefreshShopUi();
        OnBowPurchased?.Invoke();
        Stage1Controller.Instance?.ShowStageMessage("کمان خریداری شد! با کلید F کلاغ روی آنتن را شکار کن");
        return true;
    }

    private void OnBuyBowClicked()
    {
        TryBuyBow();
    }

    private void SetStatus(string message, bool success)
    {
        if (statusText == null) return;
        statusText.text = message;
        statusText.color = success
            ? new Color(0.10f, 0.60f, 0.25f)
            : new Color(0.85f, 0.18f, 0.15f);
        statusText.gameObject.SetActive(true);
    }

    public void RefreshShopUi()
    {
        int coins = coinWallet != null ? coinWallet.Coins : 0;
        if (coinsLabelText != null)
        {
            coinsLabelText.text = $"موجودی سکه: {coins}";
        }

        if (buyBowButton != null)
        {
            buyBowButton.interactable = !HasBow;
        }

        if (buyBowButtonText != null)
        {
            buyBowButtonText.text = HasBow ? "خریداری شد ✓" : $"خرید کمان ({bowPrice} سکه)";
        }
    }

    private void BuildShopTabAndPage()
    {
        if (tabController == null || tabController.pages == null || tabController.pages.Length == 0)
        {
            return;
        }

        GameObject templatePage = tabController.pages[0];
        if (templatePage == null || templatePage.transform.parent == null) return;

        Transform pagesParent = templatePage.transform.parent;

        // ساخت صفحه فروشگاه هم‌اندازهٔ بقیه تب‌های منو
        shopPage = new GameObject("ShopPage", typeof(RectTransform), typeof(Image));
        shopPage.transform.SetParent(pagesParent, false);
        RectTransform pageRect = shopPage.GetComponent<RectTransform>();
        RectTransform templateRect = templatePage.GetComponent<RectTransform>();
        pageRect.anchorMin = templateRect.anchorMin;
        pageRect.anchorMax = templateRect.anchorMax;
        pageRect.pivot = templateRect.pivot;
        pageRect.anchoredPosition = templateRect.anchoredPosition;
        pageRect.sizeDelta = templateRect.sizeDelta;
        pageRect.offsetMin = templateRect.offsetMin;
        pageRect.offsetMax = templateRect.offsetMax;

        Image pageBg = shopPage.GetComponent<Image>();
        pageBg.color = new Color(0.96f, 0.94f, 0.90f, 0.98f);

        // عنوان فروشگاه
        CreateRtlText(shopPage.transform, "ShopTitle", "فروشگاه",
            new Vector2(0f, 150f), new Vector2(360f, 52f), 32f,
            new Color(0.15f, 0.12f, 0.08f), FontStyles.Bold);

        // نمایش موجودی سکه
        coinsLabelText = CreateRtlText(shopPage.transform, "ShopCoins", "موجودی سکه: 0",
            new Vector2(0f, 102f), new Vector2(360f, 36f), 22f,
            new Color(0.82f, 0.42f, 0.02f), FontStyles.Bold);

        // کارت آیتم کمان
        GameObject cardGo = new GameObject("BowCard", typeof(RectTransform), typeof(Image));
        cardGo.transform.SetParent(shopPage.transform, false);
        RectTransform cardRect = cardGo.GetComponent<RectTransform>();
        cardRect.sizeDelta = new Vector2(360f, 210f);
        cardRect.anchoredPosition = new Vector2(0f, -20f);
        cardGo.GetComponent<Image>().color = new Color(1f, 1f, 1f, 1f);

        if (bowSprite != null)
        {
            GameObject iconGo = new GameObject("BowIcon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(cardGo.transform, false);
            RectTransform iconRect = iconGo.GetComponent<RectTransform>();
            iconRect.sizeDelta = new Vector2(90f, 90f);
            iconRect.anchoredPosition = new Vector2(0f, 44f);
            Image iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = bowSprite;
            iconImg.preserveAspect = true;
        }

        CreateRtlText(cardGo.transform, "BowName", "کمان شکارچی",
            new Vector2(0f, -14f), new Vector2(280f, 34f), 22f,
            new Color(0.10f, 0.10f, 0.10f), FontStyles.Bold);

        // دکمه خرید کمان
        GameObject btnGo = new GameObject("BuyBowButton", typeof(RectTransform), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(cardGo.transform, false);
        RectTransform btnRect = btnGo.GetComponent<RectTransform>();
        btnRect.sizeDelta = new Vector2(250f, 52f);
        btnRect.anchoredPosition = new Vector2(0f, -64f);
        Image btnImg = btnGo.GetComponent<Image>();
        btnImg.color = new Color(0.96f, 0.52f, 0.08f, 1f);

        buyBowButton = btnGo.GetComponent<Button>();
        buyBowButton.targetGraphic = btnImg;
        buyBowButton.onClick.AddListener(OnBuyBowClicked);

        buyBowButtonText = CreateRtlText(btnGo.transform, "BuyBowText", $"خرید کمان ({bowPrice} سکه)",
            Vector2.zero, new Vector2(236f, 44f), 19f, Color.white, FontStyles.Bold);

        statusText = CreateRtlText(shopPage.transform, "ShopStatus", string.Empty,
            new Vector2(0f, -158f), new Vector2(460f, 40f), 18f,
            new Color(0.10f, 0.60f, 0.25f), FontStyles.Normal);
        statusText.gameObject.SetActive(false);

        // اضافه کردن دکمه تب «فروشگاه» به tabControler
        int newTabIndex = tabController.pages.Length;
        Image newTabImage = null;
        if (tabController.tabsImages != null && tabController.tabsImages.Length > 0 && tabController.tabsImages[0] != null)
        {
            Image templateTab = tabController.tabsImages[0];
            GameObject tabGo = Instantiate(templateTab.gameObject, templateTab.transform.parent);
            tabGo.name = "ShopTabButton";
            newTabImage = tabGo.GetComponent<Image>();
            newTabImage.color = Color.gray;

            Button tabBtn = tabGo.GetComponent<Button>();
            if (tabBtn == null) tabBtn = tabGo.AddComponent<Button>();
            tabBtn.onClick = new Button.ButtonClickedEvent();
            int capturedIndex = newTabIndex;
            tabBtn.onClick.AddListener(() => tabController.activatetab(capturedIndex));

            RTLTextMeshPro rtlLabel = tabGo.GetComponentInChildren<RTLTextMeshPro>(true);
            if (rtlLabel != null)
            {
                rtlLabel.text = "فروشگاه";
                if (activeFont != null) rtlLabel.font = activeFont;
            }
            else
            {
                TMP_Text tmpLabel = tabGo.GetComponentInChildren<TMP_Text>(true);
                if (tmpLabel != null) tmpLabel.text = "فروشگاه";
            }
        }

        // ثبت صفحه و تب جدید داخل آرایه‌های tabControler
        Array.Resize(ref tabController.pages, newTabIndex + 1);
        tabController.pages[newTabIndex] = shopPage;

        if (newTabImage != null)
        {
            Array.Resize(ref tabController.tabsImages, newTabIndex + 1);
            tabController.tabsImages[newTabIndex] = newTabImage;
        }

        shopPage.SetActive(false);
    }

    private RTLTextMeshPro CreateRtlText(Transform parent, string name, string text,
        Vector2 anchoredPos, Vector2 size, float fontSize, Color color, FontStyles style)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        RTLTextMeshPro tmp = go.AddComponent<RTLTextMeshPro>();
        if (activeFont != null) tmp.font = activeFont;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static TMP_FontAsset FindFallbackFont()
    {
        RTLTextMeshPro existing = FindFirstObjectByType<RTLTextMeshPro>(FindObjectsInactive.Include);
        if (existing != null && existing.font != null) return existing.font;
        return TMP_Settings.defaultFontAsset;
    }
}
