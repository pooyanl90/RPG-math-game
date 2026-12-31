using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// کنترلر مرحله ۱ بازی (کلاغ‌ها و بشکه):
/// ۱) بازیکن با استاد ریاضی صحبت می‌کند و مسئله کلاغ‌ها را می‌شنود (جواب: ۱۹۷).
/// ۲) با دکمه سبز پایین صفحه، فیلد جواب باز می‌شود؛ جواب درست = جایزه سکه.
/// ۳) بازیکن یک کلاغ، یک بشکه و یک بطری آب در محله پیدا می‌کند (می‌روند در کوله‌پشتی).
/// ۴) در کوله‌پشتی بطری آب را روی بشکه می‌کشد؛ بشکه پر از آب می‌شود و بطری حذف می‌شود.
/// ۵) حجم بشکه (۴.۵ متر مکعب) با فیلد جواب ثبت می‌شود.
/// ۶) در پایان در کوله‌پشتی کلاغ را روی بشکه می‌کشد؛ اسپرایت بشکه به «بشکهٔ پر از آب با کلاغ مرده» عوض می‌شود و برنامه حجم کلاغ (۰.۰۰۱۵ متر مکعب) را اعلام می‌کند.
/// هیچ دکمهٔ پایینی برای گذاشتن بشکه/پر کردن آب/انداختن کلاغ وجود ندارد؛ همه‌چیز با درگ در کوله‌پشتی انجام می‌شود.
/// راهنما (Hint) در هر مسئله مرحله‌به‌مرحله نشان داده می‌شود. هزینه راهنما با فیلد
/// hintCostMode مشخص می‌شود: DeductFromReward = کسر از پاداش آینده،
/// SpendFromWallet = پرداخت همان لحظه از کیف پول، Both = هر دو.
/// پیشرفت مرحله در saveData ذخیره می‌شود (فیلدهای stage1...).
/// </summary>
public class Stage1Controller : MonoBehaviour
{
    public static Stage1Controller Instance { get; private set; }

    [Header("ارجاع‌های صحنه (اگر خالی باشند، برنامه خودش پیدایشان می‌کند)")]
    [Tooltip("NPC استاد ریاضی. اگر خالی باشد، برنامه NPC با نام «ریاضی» را پیدا می‌کند.")]
    public NPC teacherNpc;

    [Tooltip("ترانسفورم بازیکن (برای گذاشتن بشکه جلوی پای او). اگر خالی باشد، از تگ Player پیدا می‌شود.")]
    public Transform playerTransform;

    [Header("آیتم‌ها")]
    [Tooltip("آیدی آیتم کلاغ روی پیرفب CrowItem.")]
    public int crowItemId = 3;

    [Tooltip("آیدی آیتم بشکه روی پیرفب BarrelItem.")]
    public int barrelItemId = 4;

    [Tooltip("آیدی آیتم بطری آب روی پیرفب WaterBottleItem.")]
    public int waterBottleItemId = 5;

    [Tooltip("اختیاری: پیرفب کلاغ برای ساخت خودکار در صحنه اگر در صحنه نباشد. اگر خالی باشد از ItemDictionary گرفته می‌شود.")]
    public GameObject crowPickupPrefab;

    [Tooltip("اختیاری: پیرفب بشکه برای ساخت خودکار در صحنه اگر در صحنه نباشد. اگر خالی باشد از ItemDictionary گرفته می‌شود.")]
    public GameObject barrelPickupPrefab;

    [Tooltip("اختیاری: پیرفب بطری آب برای ساخت خودکار در صحنه اگر در صحنه نباشد. اگر خالی باشد از ItemDictionary گرفته می‌شود.")]
    public GameObject waterBottlePickupPrefab;

    [Header("اسپرایت‌های بشکه (در Inspector ست کن)")]
    [Tooltip("اسپرایت بشکهٔ خالی؛ وقتی بشکه در کوله‌پشتی است.")]
    public Sprite emptyBarrelSprite;

    [Tooltip("اسپرایت بشکهٔ پر از آب؛ بعد از کشیدن بطری آب روی بشکه در کوله‌پشتی نمایش داده می‌شود.")]
    public Sprite fullBarrelSprite;

    [Tooltip("اسپرایت بشکهٔ پر از آب با کلاغ مرده درون آن؛ بعد از کشیدن کلاغ روی بشکه در کوله‌پشتی نمایش داده می‌شود. اگر خالی باشد، از fullBarrelSprite استفاده می‌شود.")]
    public Sprite fullCrowBarrelSprite;

    [Header("فونت قابل تغییر (SDF)")]
    [Tooltip("اگر این فونت ست شود، برای دراپ‌داون یکا و متن‌های جدید از همین فونت SDF استفاده می‌شود.")]
    public TMP_FontAsset customSdfFont;

    [Header("جایزه‌ها (از اینجا قابل تغییرند)")]
    [Tooltip("پاداش پایه حل مسئله کلاغ‌ها (بدون راهنما).")]
    public int crowProblemBaseReward = 3000;

    [Tooltip("پاداش پایه حل مسئله حجم بشکه (بدون راهنما).")]
    public int barrelProblemBaseReward = 3000;

    [Tooltip("پاداش پایه حل مسئله حجم کلاغ (بدون راهنما).")]
    public int crowVolumeProblemBaseReward = 3000;

    /// <summary>مدل پرداخت هزینه راهنما: کسر از پاداش آینده، پرداخت از کیف پول فعلی، یا هر دو.</summary>
    public enum HintCostMode
    {
        DeductFromReward = 0,
        SpendFromWallet = 1,
        Both = 2
    }

    [Tooltip("مدل هزینه راهنما. پیش‌فرض: DeductFromReward (از پاداش آینده کم می‌شود؛ چون شروع بازی سکه‌ای در کیف پول نیست).")]
    public HintCostMode hintCostMode = HintCostMode.DeductFromReward;

    [Tooltip("اگر مدل SpendFromWallet یا Both باشد، به ازای هر گام راهنما این مقدار سکه همان لحظه از کیف پول کم می‌شود.")]
    public int hintWalletCost = 2000;

    [Tooltip("اگر مدل DeductFromReward یا Both باشد، به ازای هر گام راهنما این مقدار از پاداش همان مسئله کم می‌شود.")]
    public int hintRewardPenalty = 500;

    [Header("جواب‌ها")]
    [Tooltip("جواب مسئله کلاغ‌ها.")]
    public float crowAnswer = 197f;

    [Tooltip("جواب حجم بشکه (متر مکعب).")]
    public float barrelAnswer = 4.5f;

    [Tooltip("جواب حجم کلاغ (متر مکعب).")]
    public float crowVolumeAnswer = 1.5f;

    [Tooltip("تلرانس قبول جواب؛ اختلاف کمتر از این مقدار جواب درست حساب می‌شود.")]
    public float answerTolerance = 0.01f;

    // وضعیت ذخیره‌شونده در سیو (توسط saveControler بازیابی/ذخیره می‌شود)
    public bool CrowProblemSolved { get; private set; }
    public int CrowHintsUsed { get; private set; }
    public bool CrowRewardGranted { get; private set; }
    public bool BarrelProblemSolved { get; private set; }
    public int BarrelHintsUsed { get; private set; }
    public bool BarrelRewardGranted { get; private set; }
    public bool CrowVolumeProblemSolved { get; private set; }
    public int CrowVolumeHintsUsed { get; private set; }
    public bool CrowVolumeRewardGranted { get; private set; }
    public bool StageCompleted { get; private set; }

    private enum StageStep
    {
        TalkToTeacher,
        AnswerCrowProblem,
        FindAndCombineInBackpack,
        AnswerBarrelProblem,
        DragCrowOntoBarrel,
        AnswerCrowVolumeProblem,
        Completed
    }

    private enum ActiveProblemType
    {
        Crow,
        Barrel,
        CrowVolume
    }

    private enum VolumeUnit
    {
        CubicCentimeter = 0, // سانتی‌متر مکعب
        CubicMeter = 1,      // متر مکعب
        CubicKilometer = 2   // کیلومتر مکعب
    }

    private StageStep currentStep = StageStep.TalkToTeacher;
    private bool talkedToTeacher;

    private bool barrelFilledInBackpack;
    private bool crowDroppedInBarrel;

    private inventoryControler inventory;
    private CoinWallet coinWallet;
    private ItemDictionary itemDictionary;
    private bool subscribedToTeacher;

    private TMP_FontAsset font;

    // ---------------- UI ----------------
    private RTLTextMeshPro objectiveText;
    private RTLTextMeshPro messageText;
    private Coroutine messageCoroutine;

    private GameObject greenButtonRoot;

    private GameObject answerPanelRoot;
    private RTLTextMeshPro answerTitleText;
    private RTLTextMeshPro answerQuestionText;
    private TMP_InputField answerInput;
    private RTLTextMeshPro feedbackText;
    private RTLTextMeshPro hintText;
    private RTLTextMeshPro rewardPreviewText;
    private RTLTextMeshPro hintButtonText;
    private ActiveProblemType activeProblem = ActiveProblemType.Crow;

    // دراپ‌داون کشویی انیمیشن‌دار یکای حجم
    private GameObject unitDropdownRoot;
    private RTLTextMeshPro unitDropdownSelectedText;
    private RectTransform unitDropdownArrow;
    private RectTransform unitDropdownListRect;
    private CanvasGroup unitDropdownListCanvasGroup;
    private VolumeUnit selectedVolumeUnit = VolumeUnit.CubicMeter;
    private bool isUnitDropdownOpen;
    private Coroutine unitDropdownAnimCoroutine;
    private const float UnitDropdownListMaxHeight = 144f;
    private const float UnitDropdownAnimDuration = 0.22f;

    private static readonly string[] VolumeUnitLabels =
    {
        "سانتی‌متر مکعب",
        "متر مکعب",
        "کیلومتر مکعب"
    };

    private GameObject crowVolumePanelRoot;

    private bool pausedByUiPanel;

    private GameObject hudRoot;
    private Transform menuTransform;
    private bool wasTeacherDialoguePanelActive;

    private readonly List<UnityEngine.Object> generatedAssets = new List<UnityEngine.Object>();

    private static readonly string CrowQuestion =
        "در دهکده‌ای ۱۰۰ خانه وجود دارد. روی هر سه خانه حداقل دو آنتن و روی هر دو آنتن حداقل سه کلاغ نشسته است. حداقل تعداد کلاغ‌های آنتن‌نشین چقدر است؟";

    private static readonly string BarrelQuestion =
        "بشکه‌ای با قطر ۲ متر داریم (پی = ۳) و آن را تا ارتفاع ۱.۵ متری پر از آب کرده‌ایم. حجم این استوانه چند متر مکعب است؟";

    private static readonly string CrowVolumeQuestion =
        "پس از اینکه کلاغ را در بشکه انداختی آب تا ارتفاع ۲ متری بالا آمد، حالا حجم کلاغ را حساب کن";

    private static readonly string[] CrowHints =
    {
        "گام ۱: تعداد آنتن‌های خانهٔ iام را ai بگیر. شرط مسئله می‌گوید برای هر سه خانه: ai + aj + ak ≥ 2",
        "گام ۲: اگر دو خانه هیچ آنتنی نداشته باشند (0 = ai = aj)، با خانهٔ سومی که فقط ۱ آنتن دارد، مجموع برابر ۱ می‌شود و شرط نقض می‌شود.",
        "گام ۳: پس حداکثر یک خانه می‌تواند بدون آنتن باشد. کمینه: یک خانه بدون آنتن و ۹۹ خانهٔ دیگر هر کدام دقیقاً ۱ آنتن. حداقل تعداد آنتن‌ها: ۹۹",
        "گام ۴: روی آنتن tام، ct کلاغ نشسته باشد. شرط: ci + cj ≥ 3. کمینه: یک آنتن با ۱ کلاغ؛ آنگاه بقیهٔ آنتن‌ها باید دست‌کم ۲ کلاغ داشته باشند.",
        "گام ۵: تعداد کل کلاغ‌ها: 1 + 98 × 2 = 197"
    };

    private static readonly string[] BarrelHints =
    {
        "گام ۱: قطر بشکه ۲ متر است، پس شعاع آن نصف قطر است: r = 1 متر.",
        "گام ۲: حجم استوانه از فرمول زیر به دست می‌آید: V = پی × r² × h",
        "گام ۳: عددها را جایگذاری کن: ۳ × ۱ × ۱.۵ = ۴.۵ متر مکعب"
    };

    private static readonly string[] CrowVolumeHints =
    {
        "گام ۱: ارتفاع آب از ۱.۵ متر به ۲ متر رسیده است، پس افزایش ارتفاع برابر ۰.۵ متر است.",
        "گام ۲: حجم کلاغ برابر حجم آب جابه‌جا شده است: V = پی × r² × Δh = ۳ × ۱ × ۰.۵",
        "گام ۳: حجم کلاغ ۱.۵ متر مکعب است. (۱ متر مکعب = ۱,۰۰۰,۰۰۰ سانتی‌متر مکعب = ۰.۰۰۰۰۰۰۰۰۱ کیلومتر مکعب)"
    };

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        EnsureReferences();
        font = customSdfFont != null ? customSdfFont : FindPersianFont();
        BuildUi();
    }

    private void Start()
    {
        EnsureReferences();
        EnsureStagePickups();
        RefreshStage();
    }

    private void Update()
    {
        if (hudRoot != null && menuTransform != null)
        {
            bool panelOpen = (answerPanelRoot != null && answerPanelRoot.activeSelf) ||
                             (crowVolumePanelRoot != null && crowVolumePanelRoot.activeSelf);
            bool shouldShow = !menuTransform.gameObject.activeInHierarchy || panelOpen;
            if (hudRoot.activeSelf != shouldShow) hudRoot.SetActive(shouldShow);
        }

        if (teacherNpc != null && teacherNpc.dialoguePanel != null)
        {
            bool dialoguePanelActive = teacherNpc.dialoguePanel.activeSelf;
            if (wasTeacherDialoguePanelActive && !dialoguePanelActive &&
                currentStep == StageStep.TalkToTeacher)
            {
                talkedToTeacher = true;
                ShowMessage("حالا جواب مسئله را با دکمهٔ سبز ثبت کن");
                RefreshStage();
            }
            wasTeacherDialoguePanelActive = dialoguePanelActive;
        }
    }

    private void EnsureReferences()
    {
        if (teacherNpc == null)
        {
            NPC[] npcs = FindObjectsByType<NPC>(FindObjectsSortMode.None);
            foreach (NPC npc in npcs)
            {
                if (npc.dialogueData != null && npc.dialogueData.npcName != null &&
                    npc.dialogueData.npcName.Contains("ریاضی"))
                {
                    teacherNpc = npc;
                    break;
                }
            }
        }

        if (teacherNpc != null && !subscribedToTeacher)
        {
            teacherNpc.OnDialogueEnded += OnTeacherDialogueEnded;
            subscribedToTeacher = true;
        }

        if (playerTransform == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) playerTransform = player.transform;
        }

        if (inventory == null)
        {
            inventory = inventoryControler.Instance != null
                ? inventoryControler.Instance
                : FindFirstObjectByType<inventoryControler>();
            if (inventory != null) inventory.OnInventoryChanged += OnInventoryChanged;
        }

        if (coinWallet == null)
        {
            coinWallet = CoinWallet.Instance != null
                ? CoinWallet.Instance
                : FindFirstObjectByType<CoinWallet>();
        }

        if (itemDictionary == null)
        {
            itemDictionary = FindFirstObjectByType<ItemDictionary>();
        }
    }

    public void RestoreStage1(bool crowProblemSolved, int crowHintsUsed, bool crowRewardGranted,
        bool barrelProblemSolved, int barrelHintsUsed, bool barrelRewardGranted, bool completed,
        bool crowVolumeProblemSolved = false, int crowVolumeHintsUsed = 0, bool crowVolumeRewardGranted = false)
    {
        CrowProblemSolved = crowProblemSolved;
        CrowHintsUsed = Mathf.Max(0, crowHintsUsed);
        CrowRewardGranted = crowRewardGranted;
        BarrelProblemSolved = barrelProblemSolved;
        BarrelHintsUsed = Mathf.Max(0, barrelHintsUsed);
        BarrelRewardGranted = barrelRewardGranted;
        CrowVolumeProblemSolved = crowVolumeProblemSolved;
        CrowVolumeHintsUsed = Mathf.Max(0, crowVolumeHintsUsed);
        CrowVolumeRewardGranted = crowVolumeRewardGranted;
        StageCompleted = completed;
        talkedToTeacher = crowProblemSolved;
        crowDroppedInBarrel = crowVolumeProblemSolved;

        if (StageCompleted)
        {
            RemoveStagePickupsFromWorld();
        }
        else if (BarrelProblemSolved)
        {
            barrelFilledInBackpack = true;
            // اگر کلاغ هم قبلاً داخل بشکه انداخته شده باشد، اسپرایت بشکهٔ پر با کلاغ مرده نمایش داده می‌شود.
            bool crowInBarrel = crowDroppedInBarrel || CrowVolumeProblemSolved;

            GameObject barrelInBackpack = FindInBackpackItem(barrelItemId);
            if (barrelInBackpack != null) SetBarrelItemSprite(barrelInBackpack, filled: true, withCrow: crowInBarrel);
        }

        EnsureStagePickups();
        RefreshStage();
    }

    private void OnTeacherDialogueEnded()
    {
        if (currentStep != StageStep.TalkToTeacher) return;

        talkedToTeacher = true;
        ShowMessage("حالا جواب مسئله را با دکمهٔ سبز ثبت کن");
        RefreshStage();
    }

    private void OnInventoryChanged()
    {
        RefreshStage();
    }

    private int CountItem(int itemId)
    {
        if (inventory == null) return 0;
        return inventory.GetItemCounts().TryGetValue(itemId, out int count) ? count : 0;
    }

    private bool HasItem(int itemId)
    {
        return CountItem(itemId) > 0;
    }

    private void RefreshStage()
    {
        // اگر کلاغ/بشکه/بطری آب هنوز در دنیا نیستند و برداشته هم نشده‌اند، دوباره می‌سازیم تا مرحله گیر نکند.
        EnsureStagePickups();

        if (StageCompleted)
        {
            currentStep = StageStep.Completed;
        }
        else if (!CrowProblemSolved)
        {
            currentStep = talkedToTeacher ? StageStep.AnswerCrowProblem : StageStep.TalkToTeacher;
        }
        else if (!BarrelProblemSolved)
        {
            currentStep = barrelFilledInBackpack ? StageStep.AnswerBarrelProblem : StageStep.FindAndCombineInBackpack;
        }
        else if (!CrowVolumeProblemSolved)
        {
            currentStep = crowDroppedInBarrel ? StageStep.AnswerCrowVolumeProblem : StageStep.DragCrowOntoBarrel;
        }
        else
        {
            currentStep = StageStep.Completed;
        }

        UpdateObjectiveUI();
    }

    private void UpdateObjectiveUI()
    {
        if (objectiveText == null) return;

        string objective;
        bool showGreenButton = false;

        switch (currentStep)
        {
            case StageStep.TalkToTeacher:
                objective = "با استاد ریاضی صحبت کن (کلید E)";
                break;

            case StageStep.AnswerCrowProblem:
                objective = "جواب مسئلهٔ کلاغ‌ها را روی دکمهٔ سبز «جواب بده» ثبت کن";
                showGreenButton = true;
                break;

            case StageStep.FindAndCombineInBackpack:
                var missing = new List<string>();
                if (!HasItem(crowItemId)) missing.Add("کلاغ");
                if (!HasItem(barrelItemId)) missing.Add("بشکه");
                if (!HasItem(waterBottleItemId)) missing.Add("بطری آب");
                objective = "حجم کلاغ را پیدا کن\n" + (missing.Count > 0
                    ? "پیدا کن: " + string.Join("، ", missing)
                    : "بطری آب را در کوله‌پشتی روی بشکه بکش");
                break;

            case StageStep.AnswerBarrelProblem:
                objective = "حجم کلاغ را پیدا کن\nحجم بشکه چقدر می‌شود؟ جواب را با دکمهٔ سبز ثبت کن";
                showGreenButton = true;
                break;

            case StageStep.DragCrowOntoBarrel:
                objective = "حجم کلاغ را پیدا کن\nکلاغ را در کوله‌پشتی روی بشکه بکش";
                break;

            case StageStep.AnswerCrowVolumeProblem:
                objective = "پس از اینکه کلاغ را در بشکه انداختی آب تا ارتفاع ۲ متری بالا آمد، حالا حجم کلاغ را حساب کن";
                showGreenButton = true;
                break;

            default: // Completed
                objective = "مرحلهٔ ۱ کامل شد! حجم کلاغ: ۱.۵ متر مکعب";
                break;
        }

        objectiveText.text = objective;

        if (greenButtonRoot != null) greenButtonRoot.SetActive(showGreenButton);
    }

    private void ShowMessage(string message)
    {
        if (messageText == null) return;

        messageText.text = message;
        messageText.gameObject.SetActive(true);

        if (messageCoroutine != null) StopCoroutine(messageCoroutine);
        messageCoroutine = StartCoroutine(HideMessageRoutine());
    }

    private IEnumerator HideMessageRoutine()
    {
        yield return new WaitForSeconds(3.5f);
        if (messageText != null) messageText.gameObject.SetActive(false);
    }

    /// <summary>پیام موقت مرحله را از بیرون (مثلاً هنگام درگ آیتم) نشان می‌دهد.</summary>
    public void ShowStageMessage(string message)
    {
        ShowMessage(message);
    }

    /// <summary>آیا این آیتم متعلق به مرحله ۱ است و نباید روی زمین رها شود؟</summary>
    public bool IsStage1Item(int itemId)
    {
        return !StageCompleted && (itemId == crowItemId || itemId == barrelItemId || itemId == waterBottleItemId);
    }

    /// <summary>
    /// وقتی بازیکن آیتم مرحله را از اینونتوری به بیرون درگ می‌کند صدا زده می‌شود.
    /// آیتم روی زمین نمی‌افتد و برمی‌گردد سر جایش؛ ترکیب‌ها فقط با کشیدن روی بشکه داخل کوله‌پشتی انجام می‌شوند.
    /// </summary>
    public void HandleStageItemDraggedOut(int itemId)
    {
        if (itemId == crowItemId)
        {
            ShowMessage("کلاغ را در کوله‌پشتی نگه دار؛ روی بشکه بکش");
        }
        else if (itemId == barrelItemId)
        {
            ShowMessage("بشکه در کوله‌پشتی می‌ماند");
        }
        else if (itemId == waterBottleItemId)
        {
            ShowMessage("بطری آب را روی بشکه بکش");
        }
    }

    // ------------------------------------------------------------------
    // ترکیب آیتم‌ها در کوله‌پشتی (بدون هیچ دکمهٔ پایینی)
    // ------------------------------------------------------------------

    private bool IsBarrelFilled()
    {
        return barrelFilledInBackpack || BarrelProblemSolved;
    }

    /// <summary>آیا رها کردن این آیتم روی بشکه، یک ترکیبِ کوله‌پشتیِ مرحله ۱ است؟</summary>
    public bool IsBackpackCombineAttempt(int draggedItemId, int targetItemId)
    {
        return !StageCompleted && targetItemId == barrelItemId &&
               (draggedItemId == waterBottleItemId || draggedItemId == crowItemId);
    }

    /// <summary>
    /// ترکیب در کوله‌پشتی (از itemDragHandler صدا زده می‌شود):
    /// بطری آب روی بشکه ← بشکه پر می‌شود (اسپرایت عوض می‌شود) و بطری حذف می‌شود.
    /// کلاغ روی بشکهٔ پر ← اسپرایت بشکه به «بشکهٔ پر از آب با کلاغ مرده» عوض می‌شود و پاپ‌آپ حجم کلاغ بالا می‌آید.
    /// برمی‌گرداند آیا ترکیب قبول شده است یا نه (حذف آیتم درگ‌شده کار itemDragHandler است).
    /// </summary>
    public bool TryBackpackCombine(int draggedItemId, GameObject targetItemObject)
    {
        if (targetItemObject == null || StageCompleted) return false;

        if (draggedItemId == waterBottleItemId)
        {
            if (!CrowProblemSolved)
            {
                ShowMessage("اول مسئلهٔ کلاغ‌ها را حل کن");
                return false;
            }
            if (IsBarrelFilled())
            {
                ShowMessage("بشکه پر از آب است");
                return false;
            }

            barrelFilledInBackpack = true;
            SetBarrelItemSprite(targetItemObject, filled: true);
            ShowMessage("بشکه پر از آب شد");
            RefreshStage();
            return true;
        }

        if (draggedItemId == crowItemId)
        {
            if (!BarrelProblemSolved)
            {
                ShowMessage(IsBarrelFilled()
                    ? "اول حجم بشکه را حساب کن"
                    : "اول بشکه را با بطری آب پر کن");
                return false;
            }

            barrelFilledInBackpack = true;
            SetBarrelItemSprite(targetItemObject, filled: true, withCrow: true);
            crowDroppedInBarrel = true;
            ShowMessage("پس از اینکه کلاغ را در بشکه انداختی آب تا ارتفاع ۲ متری بالا آمد! حالا حجم کلاغ را حساب کن");
            RefreshStage();
            return true;
        }

        return false;
    }

    /// <summary>
    /// اسپرایت آیتم بشکه در کوله‌پشتی را تنظیم می‌کند: خالی / پر از آب / پر از آب با کلاغ مرده.
    /// اگر اسپرایت ست نشده باشد، با تغییر رنگ آیتم پر بودن را نشان می‌دهد تا مرحله بدون اسپرایت هم قابل بازی باشد.
    /// </summary>
    private void SetBarrelItemSprite(GameObject barrelItemObject, bool filled, bool withCrow = false)
    {
        if (barrelItemObject == null) return;

        Sprite sprite = null;
        if (withCrow)
        {
            sprite = fullCrowBarrelSprite != null ? fullCrowBarrelSprite : fullBarrelSprite;
        }
        else
        {
            sprite = filled ? fullBarrelSprite : emptyBarrelSprite;
        }

        Image image = barrelItemObject.GetComponent<Image>();
        if (image == null) image = barrelItemObject.GetComponentInChildren<Image>(true);
        if (image != null)
        {
            if (sprite != null)
            {
                image.sprite = sprite;
                image.color = Color.white;
            }
            else
            {
                image.color = filled
                    ? new Color(0.45f, 0.75f, 1f)
                    : new Color(0.75f, 0.45f, 0.18f);
            }
        }

        SpriteRenderer renderer = barrelItemObject.GetComponent<SpriteRenderer>();
        if (renderer != null && sprite != null) renderer.sprite = sprite;
    }

    /// <summary>آبجکت آیتم را از داخل اسلات‌های اینونتوری/هات‌بار پیدا می‌کند (نه آیتم رها در دنیا).</summary>
    private GameObject FindInBackpackItem(int itemId)
    {
        Item[] items = FindObjectsByType<Item>(FindObjectsSortMode.None);
        foreach (Item item in items)
        {
            if (item.Id == itemId && item.transform.parent != null) return item.gameObject;
        }
        return null;
    }

    private void RemoveStagePickupsFromWorld()
    {
        Item[] items = FindObjectsByType<Item>(FindObjectsSortMode.None);
        foreach (Item item in items)
        {
            if (item.transform.parent == null &&
                (item.Id == crowItemId || item.Id == barrelItemId || item.Id == waterBottleItemId))
            {
                Destroy(item.gameObject);
            }
        }
    }

    private void EnsureStagePickups()
    {
        if (StageCompleted) return;

        EnsureReferences();

        if (!HasItem(crowItemId) && FindWorldItem(crowItemId) == null)
        {
            SpawnStagePickup(crowItemId, crowPickupPrefab, new Vector3(-7.8f, -0.2f, 0f));
        }

        if (!HasItem(barrelItemId) && FindWorldItem(barrelItemId) == null)
        {
            SpawnStagePickup(barrelItemId, barrelPickupPrefab, new Vector3(-4.7f, -0.2f, 0f));
        }

        if (!IsBarrelFilled() && !HasItem(waterBottleItemId) && FindWorldItem(waterBottleItemId) == null)
        {
            SpawnStagePickup(waterBottleItemId, waterBottlePickupPrefab, new Vector3(-6.2f, -0.2f, 0f));
        }
    }

    private Item FindWorldItem(int itemId)
    {
        Item[] items = FindObjectsByType<Item>(FindObjectsSortMode.None);
        foreach (Item item in items)
        {
            if (item.transform.parent == null && item.Id == itemId) return item;
        }
        return null;
    }

    private void SpawnStagePickup(int itemId, GameObject assignedPrefab, Vector3 position)
    {
        GameObject prefab = assignedPrefab;
        if (prefab == null && itemDictionary != null)
        {
            prefab = itemDictionary.GetItemPrefab(itemId);
        }

        if (prefab == null)
        {
            Debug.LogWarning($"Stage1Controller: پیرفب آیتم با آیدی {itemId} پیدا نشد؛ آن را در ItemDictionary اضافه کن.");
            return;
        }

        Instantiate(prefab, position, Quaternion.identity);
    }

    // ------------------------------------------------------------------
    // پنل جواب (دکمه سبز پایین صفحه، فقط برای سؤال‌های ریاضی)
    // ------------------------------------------------------------------

    private void OnGreenButtonClicked()
    {
        if (currentStep == StageStep.AnswerCrowProblem)
        {
            OpenAnswerPanel(ActiveProblemType.Crow);
        }
        else if (currentStep == StageStep.AnswerBarrelProblem)
        {
            OpenAnswerPanel(ActiveProblemType.Barrel);
        }
        else if (currentStep == StageStep.AnswerCrowVolumeProblem)
        {
            OpenAnswerPanel(ActiveProblemType.CrowVolume);
        }
    }

    private void OpenAnswerPanel(ActiveProblemType problemType)
    {
        activeProblem = problemType;

        bool isCrowVolume = problemType == ActiveProblemType.CrowVolume;
        switch (problemType)
        {
            case ActiveProblemType.Crow:
                answerTitleText.text = "مسئلهٔ کلاغ‌ها";
                answerQuestionText.text = CrowQuestion;
                break;
            case ActiveProblemType.Barrel:
                answerTitleText.text = "حجم بشکه";
                answerQuestionText.text = BarrelQuestion;
                break;
            case ActiveProblemType.CrowVolume:
                answerTitleText.text = "حجم کلاغ";
                answerQuestionText.text = CrowVolumeQuestion;
                break;
        }

        // چیدمان فیلد عدد و باکس کشویی یکا (رو به روی هم برای سؤال حجم کلاغ)
        RectTransform inputRect = answerInput.GetComponent<RectTransform>();
        if (isCrowVolume)
        {
            inputRect.anchoredPosition = new Vector2(-115f, 18f);
            inputRect.sizeDelta = new Vector2(270f, 62f);
            if (unitDropdownRoot != null)
            {
                unitDropdownRoot.SetActive(true);
                selectedVolumeUnit = VolumeUnit.CubicMeter;
                UpdateUnitDropdownLabel();
                CloseUnitDropdownImmediate();
            }
        }
        else
        {
            inputRect.anchoredPosition = new Vector2(0f, 18f);
            inputRect.sizeDelta = new Vector2(430f, 62f);
            if (unitDropdownRoot != null)
            {
                CloseUnitDropdownImmediate();
                unitDropdownRoot.SetActive(false);
            }
        }

        answerInput.text = string.Empty;
        feedbackText.text = string.Empty;
        feedbackText.gameObject.SetActive(false);

        int hintsUsed = GetActiveHintsUsed();
        string[] hints = GetActiveHints();
        hintText.text = hintsUsed > 0 && hintsUsed <= hints.Length ? hints[hintsUsed - 1] : string.Empty;
        hintText.gameObject.SetActive(!string.IsNullOrEmpty(hintText.text));

        UpdateRewardPreview();
        UpdateHintButtonText();

        answerPanelRoot.transform.SetAsLastSibling();
        answerPanelRoot.SetActive(true);
        PauseForPanel();
        answerInput.ActivateInputField();
    }

    private void CloseAnswerPanel()
    {
        CloseUnitDropdownImmediate();
        answerPanelRoot.SetActive(false);
        UnpauseAfterPanel();
    }

    private string[] GetActiveHints()
    {
        return activeProblem switch
        {
            ActiveProblemType.Crow => CrowHints,
            ActiveProblemType.Barrel => BarrelHints,
            _ => CrowVolumeHints
        };
    }

    private int GetActiveHintsUsed()
    {
        return activeProblem switch
        {
            ActiveProblemType.Crow => CrowHintsUsed,
            ActiveProblemType.Barrel => BarrelHintsUsed,
            _ => CrowVolumeHintsUsed
        };
    }

    private void SetActiveHintsUsed(int used)
    {
        switch (activeProblem)
        {
            case ActiveProblemType.Crow:
                CrowHintsUsed = used;
                break;
            case ActiveProblemType.Barrel:
                BarrelHintsUsed = used;
                break;
            case ActiveProblemType.CrowVolume:
                CrowVolumeHintsUsed = used;
                break;
        }
    }

    private int GetActiveBaseReward()
    {
        return activeProblem switch
        {
            ActiveProblemType.Crow => crowProblemBaseReward,
            ActiveProblemType.Barrel => barrelProblemBaseReward,
            _ => crowVolumeProblemBaseReward
        };
    }

    private void OnHintClicked()
    {
        string[] hints = GetActiveHints();
        int used = GetActiveHintsUsed();

        if (used >= hints.Length)
        {
            ShowFeedback("همهٔ راهنمای این مسئله نشان داده شده است", success: false);
            return;
        }

        bool spendFromWallet = hintCostMode == HintCostMode.SpendFromWallet ||
                               hintCostMode == HintCostMode.Both;
        if (spendFromWallet)
        {
            if (coinWallet == null) EnsureReferences();

            if (coinWallet == null || !coinWallet.TrySpendCoins(hintWalletCost))
            {
                ShowFeedback($"سکهٔ کافی نداری؛ هر گام راهنما {hintWalletCost} سکه است", success: false);
                return;
            }
        }

        used++;
        SetActiveHintsUsed(used);

        hintText.text = hints[used - 1];
        hintText.gameObject.SetActive(true);

        if (spendFromWallet)
        {
            ShowFeedback($"راهنما خریدی! {hintWalletCost}- سکه از کیف پول کم شد", success: true);
        }
        else
        {
            ShowFeedback("راهنما را دیدی؛ هزینه‌اش از پاداش این مسئله کم می‌شود", success: true);
        }

        UpdateRewardPreview();
        UpdateHintButtonText();
    }

    private int CurrentReward(int baseReward, int hintsUsed)
    {
        int penaltyPerHint = hintCostMode == HintCostMode.SpendFromWallet ? 0 : hintRewardPenalty;
        return Mathf.Max(0, baseReward - hintsUsed * penaltyPerHint);
    }

    private void UpdateHintButtonText()
    {
        if (hintButtonText == null) return;

        if (hintCostMode == HintCostMode.SpendFromWallet)
        {
            hintButtonText.text = $"راهنما ({hintWalletCost} سکه)";
        }
        else if (hintCostMode == HintCostMode.Both)
        {
            hintButtonText.text = $"راهنما ({hintWalletCost} سکه)";
        }
        else
        {
            hintButtonText.text = $"راهنما (-{hintRewardPenalty} سکه)";
        }
    }

    private void UpdateRewardPreview()
    {
        int baseReward = GetActiveBaseReward();
        int used = GetActiveHintsUsed();
        int reward = CurrentReward(baseReward, used);

        if (hintCostMode == HintCostMode.SpendFromWallet)
        {
            rewardPreviewText.text = $"پاداش حل مسئله: {baseReward} سکه | هر راهنما: {hintWalletCost} سکه";
        }
        else if (hintCostMode == HintCostMode.Both)
        {
            rewardPreviewText.text = $"پاداش فعلی: {reward} سکه | هر راهنما: {hintWalletCost} سکه از کیف پول + {hintRewardPenalty} سکه کسر از پاداش";
        }
        else
        {
            rewardPreviewText.text = used > 0
                ? $"پاداش فعلی: {reward} سکه ({used} راهنما × {hintRewardPenalty} سکه کم شده)"
                : $"پاداش حل مسئله: {reward} سکه — هر راهنما {hintRewardPenalty} سکه کم می‌کند";
        }
    }

    private void OnSubmitClicked()
    {
        if (!TryParseAnswerDouble(answerInput.text, out double value))
        {
            ShowFeedback("عدد جواب را وارد کن", success: false);
            return;
        }

        if (activeProblem == ActiveProblemType.CrowVolume)
        {
            double expectedVolume = GetExpectedCrowVolumeInUnit(selectedVolumeUnit);
            double tolerance = Math.Max(expectedVolume * 0.01d, 1e-12d);
            if (Math.Abs(value - expectedVolume) > tolerance)
            {
                ShowFeedback("جواب با یکای انتخاب‌شده درست نیست، دوباره تلاش کن", success: false);
                return;
            }
        }
        else
        {
            double expected = activeProblem == ActiveProblemType.Crow ? crowAnswer : barrelAnswer;
            if (Math.Abs(value - expected) > answerTolerance)
            {
                ShowFeedback("جواب درست نیست، دوباره تلاش کن", success: false);
                return;
            }
        }

        int baseReward = GetActiveBaseReward();
        int used = GetActiveHintsUsed();
        int reward = CurrentReward(baseReward, used);

        if (coinWallet == null) EnsureReferences();

        if (activeProblem == ActiveProblemType.Crow)
        {
            CrowProblemSolved = true;
            if (!CrowRewardGranted)
            {
                coinWallet?.AddCoins(reward);
                CrowRewardGranted = true;
            }
            CloseAnswerPanel();
            ShowMessage($"آفرین! جواب درست بود. +{reward} سکه");
            RefreshStage();
        }
        else if (activeProblem == ActiveProblemType.Barrel)
        {
            BarrelProblemSolved = true;
            if (!BarrelRewardGranted)
            {
                coinWallet?.AddCoins(reward);
                BarrelRewardGranted = true;
            }
            CloseAnswerPanel();
            ShowMessage($"آفرین! جواب درست بود. +{reward} سکه");
            RefreshStage();
        }
        else
        {
            CrowVolumeProblemSolved = true;
            if (!CrowVolumeRewardGranted)
            {
                coinWallet?.AddCoins(reward);
                CrowVolumeRewardGranted = true;
            }
            StageCompleted = true;
            CloseAnswerPanel();
            ShowMessage($"آفرین! حجم کلاغ درست بود. +{reward} سکه");
            ShowCrowVolumeAnnouncement();
            RefreshStage();
        }
    }

    private double GetExpectedCrowVolumeInUnit(VolumeUnit unit)
    {
        double metersCubed = crowVolumeAnswer;
        return unit switch
        {
            VolumeUnit.CubicCentimeter => metersCubed * 1_000_000d,
            VolumeUnit.CubicKilometer => metersCubed / 1_000_000_000d,
            _ => metersCubed
        };
    }

    private void ShowFeedback(string message, bool success)
    {
        feedbackText.text = message;
        feedbackText.color = success
            ? new Color(0.10f, 0.60f, 0.25f)
            : new Color(0.85f, 0.15f, 0.15f);
        feedbackText.gameObject.SetActive(true);
    }

    private static bool TryParseAnswerDouble(string text, out double value)
    {
        value = 0d;
        if (string.IsNullOrWhiteSpace(text)) return false;

        var builder = new StringBuilder();
        foreach (char ch in text.Trim())
        {
            if (ch >= '\u06F0' && ch <= '\u06F9') builder.Append((char)('0' + (ch - '\u06F0')));
            else if (ch >= '\u0660' && ch <= '\u0669') builder.Append((char)('0' + (ch - '\u0660')));
            else if (ch == '\u066B' || ch == ',' || ch == '/' || ch == '\u00F7') builder.Append('.');
            else if (ch != ' ') builder.Append(ch);
        }

        return double.TryParse(builder.ToString(), NumberStyles.Float,
            CultureInfo.InvariantCulture, out value);
    }

    // ------------------------------------------------------------------
    // پنل اعلام حجم کلاغ (پایان مرحله)
    // ------------------------------------------------------------------

    private void ShowCrowVolumeAnnouncement()
    {
        crowVolumePanelRoot.transform.SetAsLastSibling();
        crowVolumePanelRoot.SetActive(true);
        PauseForPanel();
    }

    private void HideCrowVolumeAnnouncement()
    {
        crowVolumePanelRoot.SetActive(false);
        UnpauseAfterPanel();
    }

    /// <summary>دکمهٔ «مرحلهٔ بعد» در پاپ‌آپ پایان: فعلاً محتوای مرحلهٔ بعد ساخته نشده؛
    /// این دکمه آماده است تا وقتی مرحلهٔ ۲ ساخته شد، منطق رفتن به آن اینجا وصل شود.</summary>
    private void OnNextStageClicked()
    {
        HideCrowVolumeAnnouncement();
        ShowMessage("مرحلهٔ بعد هنوز ساخته نشده است");
    }

    /// <summary>دکمهٔ «تکرار این مرحله» در پاپ‌آپ پایان: همهٔ پیشرفت مرحلهٔ ۱ را از اول می‌کند.</summary>
    private void OnRepeatStageClicked()
    {
        HideCrowVolumeAnnouncement();
        ResetStageForReplay();
    }

    private void ResetStageForReplay()
    {
        CrowProblemSolved = false;
        CrowHintsUsed = 0;
        CrowRewardGranted = false;
        BarrelProblemSolved = false;
        BarrelHintsUsed = 0;
        BarrelRewardGranted = false;
        CrowVolumeProblemSolved = false;
        CrowVolumeHintsUsed = 0;
        CrowVolumeRewardGranted = false;
        StageCompleted = false;
        talkedToTeacher = false;

        barrelFilledInBackpack = false;
        crowDroppedInBarrel = false;

        GameObject barrelInBackpack = FindInBackpackItem(barrelItemId);
        if (barrelInBackpack != null) SetBarrelItemSprite(barrelInBackpack, filled: false);

        // آیتم‌های رها در دنیای بازی پاک می‌شوند تا یک دست کلاغ، بشکه و بطری آب تازه ساخته شود.
        RemoveStagePickupsFromWorld();

        EnsureStagePickups();
        RefreshStage();
        ShowMessage("مرحلهٔ ۱ از اول شروع شد؛ با استاد صحبت کن");
    }

    private void PauseForPanel()
    {
        if (pausedByUiPanel) return;
        PuaseController.SetPuase(true);
        pausedByUiPanel = true;
    }

    private void UnpauseAfterPanel()
    {
        if (!pausedByUiPanel) return;
        PuaseController.SetPuase(false);
        pausedByUiPanel = false;
    }

    // ------------------------------------------------------------------
    // ساخت UI
    // ------------------------------------------------------------------

    private void BuildUi()
    {
        Transform parent = FindUiCanvasTransform();

        hudRoot = CreateUiObject("Stage1Hud", parent,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        RectTransform hudRect = hudRoot.GetComponent<RectTransform>();
        hudRect.offsetMin = Vector2.zero;
        hudRect.offsetMax = Vector2.zero;

        // HUD بالاترین لایه UI قرار می‌گیرد تا دکمه‌های مرحله زیر هات‌بار و منو پنهان نشوند.
        // (وقتی منوی بازی باز است، HUD در Update موقتاً پنهان می‌شود.)
        hudRoot.transform.SetAsLastSibling();
        menuTransform = FindMenuTransform();

        // بنر هدف مرحله (بالای صفحه)
        GameObject bannerGo = CreateUiObject("ObjectiveBanner", hudRoot.transform,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -12f), new Vector2(760f, 92f));
        Image bannerImage = bannerGo.AddComponent<Image>();
        bannerImage.sprite = CreateRoundedSprite(760, 92, 24,
            new Color(1f, 1f, 1f), new Color(0.92f, 0.92f, 0.92f),
            new Color(1f, 0.55f, 0.10f));
        bannerImage.raycastTarget = false;

        GameObject objectiveGo = CreateUiObject("ObjectiveText", bannerGo.transform,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        RectTransform objectiveRect = objectiveGo.GetComponent<RectTransform>();
        objectiveRect.offsetMin = new Vector2(18f, 6f);
        objectiveRect.offsetMax = new Vector2(-18f, -6f);
        objectiveText = objectiveGo.AddComponent<RTLTextMeshPro>();
        objectiveText.font = font;
        objectiveText.alignment = TMPro.TextAlignmentOptions.Center;
        objectiveText.fontSize = 23f;
        objectiveText.fontStyle = FontStyles.Bold;
        objectiveText.color = new Color(0.08f, 0.08f, 0.08f);
        objectiveText.textWrappingMode = TMPro.TextWrappingModes.Normal;
        objectiveText.overflowMode = TextOverflowModes.Overflow;
        objectiveText.raycastTarget = false;

        // پیام موقت وسط بالای صفحه (مثل «آفرین! +۳۰۰۰ سکه»)
        messageText = CreateText(hudRoot.transform, "StageMessage", string.Empty,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -112f), new Vector2(720f, 40f),
            24f, new Color(0.90f, 0.35f, 0.0f));
        messageText.gameObject.SetActive(false);

        // دکمه سبز جواب در پایین صفحه (فقط برای سؤال‌های ریاضی؛ هیچ دکمهٔ تعاملی با آیتم‌ها وجود ندارد)
        CreateButton(hudRoot.transform, "GreenAnswerButton", "جواب بده",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 118f), new Vector2(280f, 66f),
            OnGreenButtonClicked,
            new Color(0.35f, 0.85f, 0.50f), new Color(0.16f, 0.68f, 0.38f),
            new Color(0.10f, 0.50f, 0.28f), Color.white,
            out _,
            fontSize: 26f);
        greenButtonRoot = hudRoot.transform.Find("GreenAnswerButton").gameObject;
        greenButtonRoot.SetActive(false);

        BuildAnswerPanel(hudRoot.transform);
        BuildCrowVolumePanel(hudRoot.transform);
    }

    private void BuildAnswerPanel(Transform hudParent)
    {
        answerPanelRoot = CreateUiObject("AnswerPanelRoot", hudParent,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        RectTransform rootRect = answerPanelRoot.GetComponent<RectTransform>();
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        Image dimImage = answerPanelRoot.AddComponent<Image>();
        dimImage.color = new Color(0f, 0f, 0f, 0.50f);
        dimImage.raycastTarget = true;

        GameObject shadowGo = CreateUiObject("AnswerCardShadow", answerPanelRoot.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -8f), new Vector2(620f, 520f));
        Image shadowImage = shadowGo.AddComponent<Image>();
        shadowImage.sprite = CreateRoundedSprite(620, 520, 36,
            Color.white, Color.white, Color.white);
        shadowImage.color = new Color(0f, 0f, 0f, 0.35f);
        shadowImage.raycastTarget = false;

        GameObject cardGo = CreateUiObject("AnswerCard", answerPanelRoot.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(620f, 520f));
        Image cardImage = cardGo.AddComponent<Image>();
        cardImage.sprite = CreateRoundedSprite(620, 520, 36,
            new Color(1f, 1f, 1f), new Color(0.92f, 0.92f, 0.92f),
            new Color(1f, 0.55f, 0.10f));
        cardImage.raycastTarget = false;
        Transform card = cardGo.transform;

        answerTitleText = CreateText(card, "Title", "مسئلهٔ کلاغ‌ها",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 200f), new Vector2(480f, 48f),
            30f, new Color(0.08f, 0.08f, 0.08f));

        answerQuestionText = CreateText(card, "Question", string.Empty,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 132f), new Vector2(540f, 104f),
            20f, new Color(0.20f, 0.20f, 0.20f), bold: false, wrap: true);

        answerInput = CreateInputField(card, "AnswerInput", "عدد جواب را وارد کن...",
            new Vector2(0f, 18f), new Vector2(430f, 62f));

        BuildUnitDropdown(card, new Vector2(140f, 18f), new Vector2(210f, 62f));
        unitDropdownRoot.SetActive(false);

        feedbackText = CreateText(card, "Feedback", string.Empty,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -42f), new Vector2(540f, 40f),
            20f, new Color(0.85f, 0.15f, 0.15f), bold: false, wrap: true);
        feedbackText.gameObject.SetActive(false);

        hintText = CreateText(card, "HintText", string.Empty,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -104f), new Vector2(540f, 80f),
            19f, new Color(0.35f, 0.35f, 0.35f), bold: false, wrap: true);
        hintText.gameObject.SetActive(false);

        rewardPreviewText = CreateText(card, "RewardPreview", string.Empty,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -166f), new Vector2(540f, 42f),
            18f, new Color(0.85f, 0.40f, 0.02f), bold: false, wrap: true);

        CreateButton(card, "SubmitButton", "ثبت جواب",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(115f, -218f), new Vector2(210f, 56f),
            OnSubmitClicked,
            new Color(1f, 0.65f, 0.20f), new Color(1f, 0.50f, 0.05f),
            new Color(0.85f, 0.40f, 0.02f), Color.white,
            out _);

        CreateButton(card, "HintButton", "راهنما",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-115f, -218f), new Vector2(210f, 56f),
            OnHintClicked,
            new Color(0.96f, 0.96f, 0.96f), new Color(0.90f, 0.90f, 0.90f),
            new Color(0.75f, 0.75f, 0.75f), new Color(0.35f, 0.35f, 0.35f),
            out hintButtonText,
            secondary: true, fontSize: 18f);

        CreateButton(card, "CloseButton", "بستن",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-245f, 205f), new Vector2(110f, 46f),
            CloseAnswerPanel,
            new Color(0.96f, 0.96f, 0.96f), new Color(0.90f, 0.90f, 0.90f),
            new Color(0.75f, 0.75f, 0.75f), new Color(0.35f, 0.35f, 0.35f),
            out _,
            secondary: true, fontSize: 22f);

        answerPanelRoot.SetActive(false);
    }

    // ------------------------------------------------------------------
    // باکس کشویی انیمیشن‌دار انتخاب یکای حجم (با فونت قابل تغییر SDF)
    // ------------------------------------------------------------------

    private void BuildUnitDropdown(Transform card, Vector2 anchoredPosition, Vector2 size)
    {
        TMP_FontAsset dropdownFont = customSdfFont != null ? customSdfFont : font;

        unitDropdownRoot = CreateUiObject("VolumeUnitDropdown", card,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            anchoredPosition, size);

        Image headerBg = unitDropdownRoot.AddComponent<Image>();
        headerBg.sprite = CreateRoundedSprite(Mathf.RoundToInt(size.x), Mathf.RoundToInt(size.y), 14,
            new Color(0.99f, 0.99f, 0.99f), new Color(0.93f, 0.93f, 0.93f),
            new Color(1f, 0.55f, 0.10f));
        headerBg.raycastTarget = true;

        Button headerButton = unitDropdownRoot.AddComponent<Button>();
        headerButton.targetGraphic = headerBg;
        headerButton.onClick.AddListener(ToggleUnitDropdown);

        // متن یکای انتخاب‌شده
        GameObject selectedGo = CreateUiObject("SelectedUnitText", unitDropdownRoot.transform,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        RectTransform selectedRect = selectedGo.GetComponent<RectTransform>();
        selectedRect.offsetMin = new Vector2(30f, 4f);
        selectedRect.offsetMax = new Vector2(-10f, -4f);
        unitDropdownSelectedText = selectedGo.AddComponent<RTLTextMeshPro>();
        unitDropdownSelectedText.font = dropdownFont;
        unitDropdownSelectedText.fontSize = 19f;
        unitDropdownSelectedText.fontStyle = FontStyles.Bold;
        unitDropdownSelectedText.color = new Color(0.12f, 0.12f, 0.12f);
        unitDropdownSelectedText.alignment = TextAlignmentOptions.Center;
        unitDropdownSelectedText.raycastTarget = false;
        UpdateUnitDropdownLabel();

        // فلش کشویی (با انیمیشن چرخش هنگام باز و بسته شدن)
        GameObject arrowGo = CreateUiObject("DropdownArrow", unitDropdownRoot.transform,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(18f, 0f), new Vector2(22f, 22f));
        unitDropdownArrow = arrowGo.GetComponent<RectTransform>();
        TMP_Text arrowText = arrowGo.AddComponent<TextMeshProUGUI>();
        arrowText.font = dropdownFont;
        arrowText.text = "▼";
        arrowText.fontSize = 16f;
        arrowText.color = new Color(0.95f, 0.45f, 0.05f);
        arrowText.alignment = TextAlignmentOptions.Center;
        arrowText.raycastTarget = false;

        // لیست بازشونده با RectMask2D و CanvasGroup برای انیمیشن نرم ارتفاع و شفافیت
        GameObject listGo = CreateUiObject("DropdownList", unitDropdownRoot.transform,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
            new Vector2(0f, -4f), new Vector2(size.x, 0f));
        unitDropdownListRect = listGo.GetComponent<RectTransform>();
        unitDropdownListCanvasGroup = listGo.AddComponent<CanvasGroup>();
        unitDropdownListCanvasGroup.alpha = 0f;
        unitDropdownListCanvasGroup.blocksRaycasts = false;
        unitDropdownListCanvasGroup.interactable = false;

        Image listBg = listGo.AddComponent<Image>();
        listBg.sprite = CreateRoundedSprite(Mathf.RoundToInt(size.x), Mathf.RoundToInt(UnitDropdownListMaxHeight), 12,
            Color.white, new Color(0.96f, 0.96f, 0.96f),
            new Color(1f, 0.55f, 0.10f));
        listBg.raycastTarget = true;

        listGo.AddComponent<RectMask2D>();

        float itemHeight = UnitDropdownListMaxHeight / VolumeUnitLabels.Length;
        for (int i = 0; i < VolumeUnitLabels.Length; i++)
        {
            int optionIndex = i;
            GameObject optionGo = CreateUiObject($"UnitOption_{i}", listGo.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -i * itemHeight), new Vector2(size.x - 8f, itemHeight));

            Image optionBg = optionGo.AddComponent<Image>();
            optionBg.color = new Color(1f, 1f, 1f, 0.01f);
            optionBg.raycastTarget = true;

            Button optionBtn = optionGo.AddComponent<Button>();
            optionBtn.targetGraphic = optionBg;
            ColorBlock colors = optionBtn.colors;
            colors.normalColor = new Color(1f, 1f, 1f, 0.01f);
            colors.highlightedColor = new Color(1f, 0.90f, 0.78f, 1f);
            colors.pressedColor = new Color(1f, 0.78f, 0.52f, 1f);
            optionBtn.colors = colors;
            optionBtn.onClick.AddListener(() => SelectUnitOption((VolumeUnit)optionIndex));

            GameObject optTextGo = CreateUiObject("Label", optionGo.transform,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            RTLTextMeshPro optText = optTextGo.AddComponent<RTLTextMeshPro>();
            optText.font = dropdownFont;
            optText.text = VolumeUnitLabels[i];
            optText.fontSize = 18f;
            optText.color = new Color(0.15f, 0.15f, 0.15f);
            optText.alignment = TextAlignmentOptions.Center;
            optText.raycastTarget = false;
        }

        listGo.SetActive(false);
    }

    private void UpdateUnitDropdownLabel()
    {
        if (unitDropdownSelectedText == null) return;
        int index = Mathf.Clamp((int)selectedVolumeUnit, 0, VolumeUnitLabels.Length - 1);
        unitDropdownSelectedText.text = VolumeUnitLabels[index];
    }

    private void ToggleUnitDropdown()
    {
        if (unitDropdownListRect == null) return;

        isUnitDropdownOpen = !isUnitDropdownOpen;
        if (isUnitDropdownOpen)
        {
            unitDropdownRoot.transform.SetAsLastSibling();
            unitDropdownListRect.gameObject.SetActive(true);
        }

        if (unitDropdownAnimCoroutine != null) StopCoroutine(unitDropdownAnimCoroutine);
        unitDropdownAnimCoroutine = StartCoroutine(AnimateUnitDropdown(isUnitDropdownOpen));
    }

    private void SelectUnitOption(VolumeUnit unit)
    {
        selectedVolumeUnit = unit;
        UpdateUnitDropdownLabel();

        isUnitDropdownOpen = false;
        if (unitDropdownAnimCoroutine != null) StopCoroutine(unitDropdownAnimCoroutine);
        unitDropdownAnimCoroutine = StartCoroutine(AnimateUnitDropdown(false));

        answerInput?.ActivateInputField();
    }

    private void CloseUnitDropdownImmediate()
    {
        isUnitDropdownOpen = false;
        if (unitDropdownAnimCoroutine != null)
        {
            StopCoroutine(unitDropdownAnimCoroutine);
            unitDropdownAnimCoroutine = null;
        }
        if (unitDropdownListRect != null)
        {
            Vector2 s = unitDropdownListRect.sizeDelta;
            s.y = 0f;
            unitDropdownListRect.sizeDelta = s;
            unitDropdownListRect.gameObject.SetActive(false);
        }
        if (unitDropdownListCanvasGroup != null)
        {
            unitDropdownListCanvasGroup.alpha = 0f;
            unitDropdownListCanvasGroup.blocksRaycasts = false;
            unitDropdownListCanvasGroup.interactable = false;
        }
        if (unitDropdownArrow != null)
        {
            unitDropdownArrow.localEulerAngles = Vector3.zero;
        }
    }

    private IEnumerator AnimateUnitDropdown(bool open)
    {
        float startHeight = unitDropdownListRect.sizeDelta.y;
        float targetHeight = open ? UnitDropdownListMaxHeight : 0f;
        float startAlpha = unitDropdownListCanvasGroup.alpha;
        float targetAlpha = open ? 1f : 0f;
        float startAngle = unitDropdownArrow != null ? unitDropdownArrow.localEulerAngles.z : 0f;
        if (startAngle > 180f) startAngle -= 360f;
        float targetAngle = open ? 180f : 0f;

        if (!open)
        {
            unitDropdownListCanvasGroup.blocksRaycasts = false;
            unitDropdownListCanvasGroup.interactable = false;
        }

        float elapsed = 0f;
        while (elapsed < UnitDropdownAnimDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / UnitDropdownAnimDuration);
            float eased = 1f - Mathf.Pow(1f - t, 3f); // EaseOutCubic

            Vector2 size = unitDropdownListRect.sizeDelta;
            size.y = Mathf.Lerp(startHeight, targetHeight, eased);
            unitDropdownListRect.sizeDelta = size;
            unitDropdownListCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, eased);

            if (unitDropdownArrow != null)
            {
                unitDropdownArrow.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(startAngle, targetAngle, eased));
            }
            yield return null;
        }

        Vector2 finalSize = unitDropdownListRect.sizeDelta;
        finalSize.y = targetHeight;
        unitDropdownListRect.sizeDelta = finalSize;
        unitDropdownListCanvasGroup.alpha = targetAlpha;
        if (unitDropdownArrow != null)
        {
            unitDropdownArrow.localEulerAngles = new Vector3(0f, 0f, targetAngle);
        }

        if (open)
        {
            unitDropdownListCanvasGroup.blocksRaycasts = true;
            unitDropdownListCanvasGroup.interactable = true;
        }
        else
        {
            unitDropdownListRect.gameObject.SetActive(false);
        }

        unitDropdownAnimCoroutine = null;
    }

    private void BuildCrowVolumePanel(Transform hudParent)
    {
        crowVolumePanelRoot = CreateUiObject("CrowVolumePanelRoot", hudParent,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        RectTransform rootRect = crowVolumePanelRoot.GetComponent<RectTransform>();
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        Image dimImage = crowVolumePanelRoot.AddComponent<Image>();
        dimImage.color = new Color(0f, 0f, 0f, 0.50f);
        dimImage.raycastTarget = true;

        GameObject shadowGo = CreateUiObject("CrowCardShadow", crowVolumePanelRoot.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -8f), new Vector2(620f, 360f));
        Image shadowImage = shadowGo.AddComponent<Image>();
        shadowImage.sprite = CreateRoundedSprite(620, 360, 36,
            Color.white, Color.white, Color.white);
        shadowImage.color = new Color(0f, 0f, 0f, 0.35f);
        shadowImage.raycastTarget = false;

        GameObject cardGo = CreateUiObject("CrowCard", crowVolumePanelRoot.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(620f, 360f));
        Image cardImage = cardGo.AddComponent<Image>();
        cardImage.sprite = CreateRoundedSprite(620, 360, 36,
            new Color(1f, 1f, 1f), new Color(0.92f, 0.92f, 0.92f),
            new Color(1f, 0.55f, 0.10f));
        cardImage.raycastTarget = false;
        Transform card = cardGo.transform;

        CreateText(card, "Title", "مرحلهٔ ۱ تمام شد!",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 122f), new Vector2(520f, 52f),
            34f, new Color(0.08f, 0.08f, 0.08f));

        CreateText(card, "Line1", "آفرین! حجم کلاغ را پیدا کردی:",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 68f), new Vector2(520f, 40f),
            22f, new Color(0.35f, 0.35f, 0.35f), bold: false);

        CreateText(card, "CrowVolume", "۰.۰۰۱۵ متر مکعب",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 18f), new Vector2(520f, 56f),
            38f, new Color(0f, 0f, 0f));

        CreateText(card, "Line2", "در مرحلهٔ بعد سراغ قفس کلاغ‌ها می‌رویم...",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -38f), new Vector2(520f, 40f),
            21f, new Color(0.35f, 0.35f, 0.35f), bold: false);

        CreateButton(card, "NextStageButton", "مرحلهٔ بعد",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(115f, -112f), new Vector2(210f, 56f),
            OnNextStageClicked,
            new Color(0.35f, 0.85f, 0.50f), new Color(0.16f, 0.68f, 0.38f),
            new Color(0.10f, 0.50f, 0.28f), Color.white,
            out _);

        CreateButton(card, "RepeatStageButton", "تکرار این مرحله",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-115f, -112f), new Vector2(210f, 56f),
            OnRepeatStageClicked,
            new Color(1f, 0.65f, 0.20f), new Color(1f, 0.50f, 0.05f),
            new Color(0.85f, 0.40f, 0.02f), Color.white,
            out _,
            fontSize: 20f);

        crowVolumePanelRoot.SetActive(false);
    }

    private RTLTextMeshPro CreateText(Transform parent, string objectName, string text,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 anchoredPosition, Vector2 size, float fontSize, Color color,
        bool bold = true, bool wrap = false)
    {
        GameObject go = CreateUiObject(objectName, parent,
            anchorMin, anchorMax, pivot, anchoredPosition, size);

        RTLTextMeshPro tmp = go.AddComponent<RTLTextMeshPro>();
        tmp.font = font;
        tmp.text = text;
        tmp.alignment = TMPro.TextAlignmentOptions.Center;
        tmp.fontSize = fontSize;
        if (bold) tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.textWrappingMode = wrap ? TMPro.TextWrappingModes.Normal : TMPro.TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.raycastTarget = false;
        return tmp;
    }

    private Button CreateButton(Transform parent, string objectName, string text,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 anchoredPosition, Vector2 size, Action onClick,
        Color topColor, Color bottomColor, Color borderColor, Color textColor,
        out RTLTextMeshPro labelText,
        bool secondary = false, float fontSize = 24f)
    {
        _ = secondary;

        GameObject bgGo = CreateUiObject(objectName, parent,
            anchorMin, anchorMax, pivot, anchoredPosition, size);

        Image bgImage = bgGo.AddComponent<Image>();
        bgImage.sprite = CreateRoundedSprite((int)size.x, (int)size.y, 20,
            topColor, bottomColor, borderColor);

        Button button = bgGo.AddComponent<Button>();
        button.targetGraphic = bgImage;
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(() => onClick.Invoke());

        GameObject textGo = CreateUiObject("Text", bgGo.transform,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        RectTransform textRect = textGo.GetComponent<RectTransform>();
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        labelText = textGo.AddComponent<RTLTextMeshPro>();
        labelText.font = font;
        labelText.text = text;
        labelText.alignment = TMPro.TextAlignmentOptions.Center;
        labelText.fontSize = fontSize;
        labelText.fontStyle = FontStyles.Bold;
        labelText.color = textColor;
        labelText.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        labelText.raycastTarget = false;

        return button;
    }

    private TMP_InputField CreateInputField(Transform parent, string objectName, string placeholderText,
        Vector2 anchoredPosition, Vector2 size)
    {
        GameObject bgGo = CreateUiObject(objectName, parent,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            anchoredPosition, size);

        Image bgImage = bgGo.AddComponent<Image>();
        bgImage.sprite = CreateRoundedSprite((int)size.x, (int)size.y, 20,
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
        textComponent.alignment = TMPro.TextAlignmentOptions.Center;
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
        placeholder.fontSize = 22f;
        placeholder.color = new Color(0.55f, 0.55f, 0.55f);
        placeholder.alignment = TMPro.TextAlignmentOptions.Center;
        placeholder.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        placeholder.raycastTarget = false;

        input.textComponent = textComponent;
        input.placeholder = placeholder;
        input.contentType = TMP_InputField.ContentType.Standard;
        input.characterLimit = 12;
        input.lineType = TMPro.TMP_InputField.LineType.SingleLine;
        input.shouldHideMobileInput = false;
        return input;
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

        var go = new GameObject("Stage1Canvas", typeof(RectTransform),
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas newCanvas = go.GetComponent<Canvas>();
        newCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        newCanvas.sortingOrder = 150;
        return go.transform;
    }

    private Transform FindMenuTransform()
    {
        GameObject menu = GameObject.Find("Menu");
        if (menu != null) return menu.transform;

        Canvas[] canvases = FindObjectsByType<Canvas>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Canvas canvas in canvases)
        {
            Transform found = FindTransformByName(canvas.transform, "Menu");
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

    private Sprite CreateRoundedSprite(int width, int height, int radius,
        Color topColor, Color bottomColor, Color borderColor, Vector2? pivot = null)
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
            new Rect(0, 0, width, height), pivot ?? new Vector2(0.5f, 0.5f), 100f);
        generatedAssets.Add(sprite);
        return sprite;
    }

    private void OnDestroy()
    {
        if (teacherNpc != null && subscribedToTeacher)
        {
            teacherNpc.OnDialogueEnded -= OnTeacherDialogueEnded;
        }

        if (inventory != null)
        {
            inventory.OnInventoryChanged -= OnInventoryChanged;
        }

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