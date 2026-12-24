//using System.Collections.Generic;
//using Unity.VisualScripting;
//using UnityEngine;

//public class QuestController : MonoBehaviour
//{
//    public static QuestController Instance { get; private set; }
//    public List<QuestProgress> activateQuests = new();
//    private QuestUi questUi;
//    private void Awake()
//    {
//        inventoryControler.Instance.OnInventoryChanged += CheckInventoryForQuests;
//    }

//    public void CheckInventoryForQuests()
//    {
//        Dictionary<int, int> itemCounts = inventoryControler.Instance.GetItemCounts();

//        foreach (QuestProgress quest in activateQuests)
//        {
//            foreach (QuestObjective questObjective in quest.objectives)
//            {
//                if (questObjective.type != objectiveType.CollectItem) continue;
//                if (!int.TryParse(questObjective.objectiveId, out int itemId)) continue;

//                int newAmount = itemCounts.TryGetValue(itemId, out int count) ? Mathf.Min(count, questObjective.requiredAmount) : 0;

//                if (questObjective.currentAmount != newAmount)
//                {
//                    questObjective.currentAmount = newAmount;
//                }
//            }
//        }

//        questUi.UpdateQuestUi();
//    }
//}
using System.Collections.Generic;
using UnityEngine;

public class QuestController : MonoBehaviour
{
    public static QuestController Instance { get; private set; }

    public List<QuestProgress> activateQuests = new();

    private QuestUi questUi;

    private void Awake()
    {
        //Instance = this;
        //questUi = FindObjectOfType<QuestUi>();

        //if (inventoryControler.Instance != null)
        //{
        //    inventoryControler.Instance.OnInventoryChanged += CheckInventoryForQuests;
        //    //CheckInventoryForQuests();
        //}
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        questUi = FindObjectOfType<QuestUi>();
        inventoryControler.Instance.OnInventoryChanged += CheckInventoryForQuests;                                                                                                                                                                                                                                                                                                                                                                                                                                                                                      
    }

    //private void OnDestroy()
    //{
    //    if (inventoryControler.Instance != null)
    //    {
    //        inventoryControler.Instance.OnInventoryChanged -= CheckInventoryForQuests;
    //    }

    //    if (Instance == this)
    //    {
    //        Instance = null;
    //    }
    //}
    public void AcceptQuest(Quest quest)
    {
        if (IsQuestActive(quest.questId)) return;

        activateQuests.Add(new QuestProgress(quest));

        questUi.UpdateQuestUi();
    }

    public bool IsQuestActive(string questId) => activateQuests.Exists(q => q.QuestId == questId);

    public void CheckInventoryForQuests()
    {
        //if (inventoryControler.Instance == null || activateQuests == null)
        //{
        //    return;
        //}

        //Dictionary<int, int> itemCounts = inventoryControler.Instance.GetItemCounts();

        //foreach (QuestProgress quest in activateQuests)
        //{
        //    if (quest == null || quest.objectives == null)
        //    {
        //        continue;
        //    }

        //    foreach (QuestObjective objective in quest.objectives)
        //    {
        //        if (objective == null || objective.type != objectiveType.CollectItem)
        //        {
        //            continue;
        //        }

        //        if (!int.TryParse(objective.objectiveId, out int itemId))
        //        {
        //            continue;
        //        }

        //        int count = itemCounts.TryGetValue(itemId, out int itemCount) ? itemCount : 0;
        //        objective.currentAmount = Mathf.Min(count, objective.requiredAmount);
        //    }
        //}

        //questUi ??= FindObjectOfType<QuestUi>();
        //if (questUi != null)
        //{
        //    questUi.UpdateQuestUi();
        //}
        Dictionary<int, int> itemCounts = inventoryControler.Instance.GetItemCounts();
        foreach(QuestProgress quest in activateQuests)
        {
            foreach(QuestObjective questObjective in quest.objectives)
            {
                if (questObjective.type != objectiveType.CollectItem) continue;
                if (!int.TryParse(questObjective.objectiveId, out int itemId)) continue;

                int newAmount = itemCounts.TryGetValue(itemId, out int count) ? Mathf.Min(count, questObjective.requiredAmount) : 0;

                if (questObjective.currentAmount != newAmount)
                {
                    questObjective.currentAmount = newAmount;
                }
            }
        }

        questUi.UpdateQuestUi();
    }
}