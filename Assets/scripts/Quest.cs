using NUnit.Framework;
using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Quests/Quest")]

public class Quest : ScriptableObject
{
    public string questId;
    public string questName;
    public string description;

    [Tooltip("تعداد سکه‌ای که پس از تکمیل کوئست به بازیکن داده می‌شود. پیش‌فرض: 200")]
    public int coinReward = 200;

    public List<QuestObjective> objectives;

    private void OnValidate()
    {
        if (string.IsNullOrEmpty(questId))
        {
            questId = questName + Guid.NewGuid().ToString();
        }
    }
}
[System.Serializable]
public class QuestObjective
{
    public string objectiveId;
    public string description;
    public objectiveType type;
    public int requiredAmount;
    public int currentAmount;

    public bool IsCompleted => currentAmount >= requiredAmount;
}

public enum objectiveType
{
    CollectItem,
    DefeatEnemy,
    ReachLocation,
    TalkToNPC,
    Custom
}

[System.Serializable]
public class QuestProgress
{
    public Quest quest;
    public List<QuestObjective> objectives;

    // وقتی یک بار کامل شود برای همیشه کامل می‌ماند (حتی اگر آیتم مصرف/دراپ شود)
    // و پیشرفت آن در UI به صورت پر (مثلاً 2/2) نمایش داده می‌شود.
    public bool isCompleted;

    // جایزه‌ی سکه‌ی این کوئست داده شده است یا نه؛ برای جلوگیری از پرداخت تکراری بعد از Load/Save.
    public bool rewardGranted;
    public QuestProgress(Quest quest)
    {
        this.quest = quest;
        objectives = new List<QuestObjective>();
        foreach (var obj in quest.objectives)
        {
            objectives.Add(new QuestObjective
            {
                objectiveId = obj.objectiveId,
                description = obj.description,
                type = obj.type,
                requiredAmount = obj.requiredAmount,
                currentAmount = 0
            });
        }
    }
    public bool IsCompleted => isCompleted
        || (objectives != null && objectives.Count > 0 && objectives.TrueForAll(o => o.IsCompleted));

    public int CoinReward => quest != null ? quest.coinReward : 0;

    public string QuestId => quest.questId;
}