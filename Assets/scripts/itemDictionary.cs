using System.Collections.Generic;
using UnityEngine;

public class ItemDictionary : MonoBehaviour
{
    public List<Item> itemPrefabs;

    private Dictionary<int, GameObject> itemDictionary;

    private void Awake()
    {
        itemDictionary = new Dictionary<int, GameObject>();

        // نکته: Id هر آیتم روی خودِ پری‌فب آن ست می‌شود (مثلاً معجون = 1، قلب = 2)
        // و اینجا نباید با Id = i+1 بازنویسی شود؛ وگرنه ترتیب لیست در Inspector
        // آی‌دی‌ها را جابه‌جا می‌کند و objectiveId کوئست دیگر با آیتم درست مچ نمی‌شود.
        foreach (Item item in itemPrefabs)
        {
            if (item == null)
            {
                Debug.LogWarning("ItemDictionary: یک خانه‌ی خالی در لیست itemPrefabs وجود دارد.");
                continue;
            }

            if (itemDictionary.ContainsKey(item.Id))
            {
                Debug.LogError($"ItemDictionary: آی‌دی تکراری {item.Id} برای آیتم {item.Name} پیدا شد.");
                continue;
            }

            itemDictionary[item.Id] = item.gameObject;
        }
    }

    public GameObject GetItemPrefab(int itemId)
    {
        itemDictionary.TryGetValue(itemId, out GameObject Prefab);
        if (Prefab == null)
        {
            Debug.LogWarning($"Item with ID {itemId} not found in the dictionary.");
        }
        return Prefab;
    }
}
