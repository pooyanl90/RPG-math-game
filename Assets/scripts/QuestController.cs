using System.Collections.Generic;
using UnityEngine;

public class QuestController : MonoBehaviour
{
    public static QuestController Instance { get; private set; }

    public List<QuestProgress> activateQuests = new();

    // فقط برای تست/شروع بازی: اگر در Inspector ست شود، این کوئست در Start فعال می‌شود.
    // در نسخه‌ی نهایی بهتر است از انتهای دیالوگ NPC با AcceptQuest(...) فعال شود.
    public Quest startingQuest;

    // فهرست همه‌ی کوئست‌هایی که بازی می‌شناسد؛ برای بازیابی پیشرفت از فایل سیو لازم است
    // (چون در JSON فقط questId ذخیره می‌شود و باید از روی آن Asset کوئست پیدا شود).
    public List<Quest> allQuests = new();

    private QuestUi questUi;
    private inventoryControler inventory;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        questUi = FindFirstObjectByType<QuestUi>();
    }

    private void Start()
    {
        // اشتراک در Start انجام می‌شود تا مطمئن باشیم Instance اینونتوری ساخته شده است.
        // (ترتیب اجرای Awakeها تضمین‌شده نیست و اشتراک در Awake می‌توانست NullReference بدهد.)
        inventory = inventoryControler.Instance;
        if (inventory == null)
        {
            Debug.LogError("QuestController: inventoryControler در صحنه پیدا نشد.");
            return;
        }

        inventory.OnInventoryChanged += CheckInventoryForQuests;

        if (startingQuest != null)
        {
            AcceptQuest(startingQuest);
        }
        else
        {
            // همگام‌سازی اولیه با آیتم‌هایی که از قبل در اینونتوری هستند (مثلاً بعد از Load بازی)
            CheckInventoryForQuests();
        }
    }

    private void OnDestroy()
    {
        if (inventory != null)
        {
            inventory.OnInventoryChanged -= CheckInventoryForQuests;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void AcceptQuest(Quest quest)
    {
        if (quest == null) return;
        if (IsQuestActive(quest.questId)) return;

        activateQuests.Add(new QuestProgress(quest));

        // باید بلافاصله با اینونتوری فعلی همگام شود؛ وگرنه اگر بازیکن از قبل
        // آیتم داشته باشد، پیشرفت تا تغییر بعدی اینونتوری 0 می‌ماند.
        CheckInventoryForQuests();
    }

    public bool IsQuestActive(string questId) => activateQuests.Exists(q => q.QuestId == questId);

    public void CheckInventoryForQuests()
    {
        if (inventoryControler.Instance == null) return;

        questUi ??= FindFirstObjectByType<QuestUi>();

        Dictionary<int, int> itemCounts = inventoryControler.Instance.GetItemCounts();

        foreach (QuestProgress quest in activateQuests)
        {
            if (quest?.objectives == null) continue;

            // کوئست کامل‌شده قفل است: نه دوباره شمرده می‌شود، نه جایزه‌اش دوباره پرداخت می‌شود.
            if (quest.isCompleted) continue;

            foreach (QuestObjective questObjective in quest.objectives)
            {
                if (questObjective.type != objectiveType.CollectItem) continue;
                if (!int.TryParse(questObjective.objectiveId, out int itemId)) continue;

                int newAmount = itemCounts.TryGetValue(itemId, out int count) ? Mathf.Min(count, questObjective.requiredAmount) : 0;

                if (questObjective.currentAmount != newAmount)
                {
                    questObjective.currentAmount = newAmount;
                }
            }

            if (quest.IsCompleted)
            {
                quest.isCompleted = true;
                GrantQuestReward(quest);
            }
        }

        questUi?.UpdateQuestUi();
    }

    /// <summary>
    /// جایزه‌ی سکه‌ی کوئست تکمیل‌شده را فقط یک بار پرداخت می‌کند.
    /// مقدار جایزه از فیلد coinReward خودِ Asset کوئست خوانده می‌شود (پیش‌فرض 200).
    /// </summary>
    private void GrantQuestReward(QuestProgress questProgress)
    {
        if (questProgress.rewardGranted) return;

        int reward = questProgress.CoinReward;
        if (reward <= 0)
        {
            questProgress.rewardGranted = true;
            return;
        }

        if (CoinWallet.Instance != null)
        {
            CoinWallet.Instance.AddCoins(reward);
            questProgress.rewardGranted = true;
            Debug.Log($"Quest completed: {questProgress.quest.questName} (+{reward} coins)");
        }
        else
        {
            Debug.LogWarning("QuestController: CoinWallet در صحنه پیدا نشد؛ جایزه‌ی سکه پرداخت نشد.");
        }
    }

    // ------------------------------------------------------------------
    // ذخیره / بازیابی پیشرفت کوئست‌ها در فایل سیو
    // ------------------------------------------------------------------

    public List<questSaveData> GetQuestSaveData()
    {
        var result = new List<questSaveData>();

        foreach (QuestProgress progress in activateQuests)
        {
            if (progress?.quest == null) continue;

            var data = new questSaveData
            {
                questId = progress.quest.questId,
                isCompleted = progress.isCompleted,
                rewardGranted = progress.rewardGranted,
                objectives = new List<questObjectiveSaveData>()
            };

            if (progress.objectives != null)
            {
                foreach (QuestObjective objective in progress.objectives)
                {
                    data.objectives.Add(new questObjectiveSaveData
                    {
                        objectiveId = objective.objectiveId,
                        currentAmount = objective.currentAmount
                    });
                }
            }

            result.Add(data);
        }

        return result;
    }

    public void RestoreQuestSaveData(List<questSaveData> data)
    {
        // سیو قدیمی (قبل از اضافه شدن این سیستم) فیلد کوئست ندارد؛
        // در این حالت پیشرفت فعلی (مثلاً startingQuest) دست نخورده می‌ماند.
        if (data == null || data.Count == 0) return;

        // اول همه‌ی پیشرفت‌های قبلی پاک می‌شوند تا بعد از Load چیزی تکراری نماند.
        activateQuests.Clear();

        foreach (questSaveData savedQuest in data)
        {
            if (savedQuest == null) continue;

            Quest questAsset = FindQuestAsset(savedQuest.questId);
            if (questAsset == null)
            {
                Debug.LogWarning($"QuestController: کوئست با questId={savedQuest.questId} " +
                                 "در allQuests یا startingQuest پیدا نشد و بازیابی نشد. " +
                                 "آن را در Inspector به لیست All Quests اضافه کن.");
                continue;
            }

            var progress = new QuestProgress(questAsset)
            {
                isCompleted = savedQuest.isCompleted,
                rewardGranted = savedQuest.rewardGranted
            };

            if (savedQuest.objectives != null)
            {
                foreach (questObjectiveSaveData savedObjective in savedQuest.objectives)
                {
                    QuestObjective objective = progress.objectives.Find(o => o.objectiveId == savedObjective.objectiveId);
                    if (objective != null)
                    {
                        objective.currentAmount = savedObjective.currentAmount;
                    }
                }
            }

            activateQuests.Add(progress);
        }

        questUi ??= FindFirstObjectByType<QuestUi>();
        questUi?.UpdateQuestUi();
    }

    private Quest FindQuestAsset(string questId)
    {
        if (startingQuest != null && startingQuest.questId == questId)
        {
            return startingQuest;
        }

        if (allQuests != null)
        {
            foreach (Quest quest in allQuests)
            {
                if (quest != null && quest.questId == questId) return quest;
            }
        }

        return null;
    }
}