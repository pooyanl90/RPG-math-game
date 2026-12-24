using System.Collections.Generic;
using UnityEngine;

public class ItemDictionary : MonoBehaviour
{
    public List <Item> itemPrefabs;
    private Dictionary<int, GameObject> itemDictionary;
    private void Awake()
    {
        itemDictionary = new Dictionary<int, GameObject>();
        for (int i = 0; i < itemPrefabs.Count; i++)
        {
            if (itemPrefabs[i] != null)
            {
                itemPrefabs[i].Id = i+1;
            }
        }
        foreach (Item item in itemPrefabs)
        {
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
