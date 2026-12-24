using NUnit.Framework;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class QuestUi : MonoBehaviour
{
    public Transform questListContent;
    public GameObject questEntryPrefab;
    public GameObject objectiveTextPrefab;

    public Quest testQuest;
    public int testObjectiveAmount;
    private List<QuestProgress> testQuests = new();
    // Start is called once before the first execution of Update after the MonoBehaviour is crea
    void Start()
    {
        for (int i = 0; i < testObjectiveAmount; i++)
        {
            testQuests.Add(new QuestProgress(testQuest));
        }
        UpdateQuestUi();
    }
    public void UpdateQuestUi()
    {
        foreach (Transform child in questListContent)
        {
            Destroy(child.gameObject);
        }
        foreach (var questProgress in testQuests)
        {
            GameObject entry = Instantiate(questEntryPrefab, questListContent);
            TMP_Text questNameText = entry.transform.Find("QuestName").GetComponent<TMP_Text>();
            Transform objectiveList = entry.transform.Find("ObjectiveList");

            questNameText.text = questProgress.quest.name;
            foreach (var objective in questProgress.objectives)
            {
                GameObject objTextGo = Instantiate(objectiveTextPrefab, objectiveList);
                TMP_Text objText = objTextGo.GetComponent<TMP_Text>();
                objText.text = $"{objective.description}  {objective.currentAmount}/{objective.requiredAmount}";
            }
        }
    }
}
