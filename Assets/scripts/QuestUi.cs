//using System.Collections.Generic;
//using TMPro;
//using UnityEngine;

//public class QuestUi : MonoBehaviour
//{
//    public Transform questListContent;
//    public GameObject questEntryPrefab;
//    public GameObject objectiveTextPrefab;

//    public Quest testQuest;
//    public int testObjectiveAmount;
//    private List<QuestProgress> testQuests = new();
//    // Start is called once before the first execution of Update after the MonoBehaviour is crea
//    void Start()
//    {
//        for (int i = 0; i < testObjectiveAmount; i++)
//        {
//            testQuests.Add(new QuestProgress(testQuest));
//        }
//        UpdateQuestUi();
//    }
//    public void UpdateQuestUi()
//    {
//        foreach (Transform child in questListContent)
//        {
//            Destroy(child.gameObject);
//        }
//        foreach (var questProgress in testQuests)
//        {
//            GameObject entry = Instantiate(questEntryPrefab, questListContent);
//            TMP_Text questNameText = entry.transform.Find("QuestName").GetComponent<TMP_Text>();
//            Transform objectiveList = entry.transform.Find("ObjectiveList");

//            questNameText.text = questProgress.quest.name;
//            foreach (var objective in questProgress.objectives)
//            {
//                GameObject objTextGo = Instantiate(objectiveTextPrefab, objectiveList);
//                TMP_Text objText = objTextGo.GetComponent<TMP_Text>();
//                objText.text = $"{objective.description}  {objective.currentAmount}/{objective.requiredAmount}";
//            }
//        }
//    }
//}
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class QuestUi : MonoBehaviour
{
    public Transform questListContent;
    public GameObject questEntryPrefab;
    public GameObject objectiveTextPrefab;

    public void UpdateQuestUi()
    {
        if (questListContent == null) return;

        // اول ورودی‌های قبلی را جمع و حذف کن (حذف حین پیمایش امن نیست).
        var children = new List<Transform>();
        foreach (Transform child in questListContent)
        {
            children.Add(child);
        }
        foreach (Transform child in children)
        {
            Destroy(child.gameObject);
        }

        // منبع داده باید activateQuests واقعیِ QuestController باشد، نه یک لیست تستی جدا.
        if (QuestController.Instance == null) return;

        foreach (var questProgress in QuestController.Instance.activateQuests)
        {
            if (questProgress?.quest == null) continue;

            GameObject entry = Instantiate(questEntryPrefab, questListContent);
            Transform questNameTransform = entry.transform.Find("QuestName");
            Transform objectiveList = entry.transform.Find("ObjectiveList");
            if (questNameTransform == null || objectiveList == null) continue;

            TMP_Text questNameText = questNameTransform.GetComponent<TMP_Text>();
            if (questNameText != null)
            {
                questNameText.text = string.IsNullOrWhiteSpace(questProgress.quest.questName)
                    ? questProgress.quest.name
                    : questProgress.quest.questName;
            }

            foreach (var objective in questProgress.objectives)
            {
                GameObject objTextGo = Instantiate(objectiveTextPrefab, objectiveList);
                TMP_Text objText = objTextGo.GetComponent<TMP_Text>();
                if (objText != null)
                {
                    objText.text = $"{objective.description}  {objective.currentAmount}/{objective.requiredAmount}";
                }
            }
        }
    }
}
