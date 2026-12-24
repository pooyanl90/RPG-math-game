using System;
using System.Collections.Generic;
using UnityEngine;

public class inventoryControler : MonoBehaviour
{
    private ItemDictionary itemDictionary;

    public GameObject inventoryPanel;
    public GameObject slotPrefab;
    public int slotCount;
    public GameObject[] itemPrefabs;

    public static inventoryControler Instance { get; private set; }
    Dictionary<int, int> itemCountCache = new();
    public event Action OnInventoryChanged;
    //Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        itemDictionary = FindObjectOfType<ItemDictionary>();
        //for (int i = 0; i < slotCount; i++)
        //{
        //    slot slot = Instantiate(slotPrefab, inventoryPanel.transform).GetComponent<slot>();
        //    if (i < itemPrefabs.Length)
        //    {
        //        GameObject item = Instantiate(itemPrefabs[i], slot.transform);
        //        item.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
        //        slot.currentItem = item;
        //    }
        //}
        ReBuildItemCounts();
    }
    public void ReBuildItemCounts()
    {
        itemCountCache.Clear();
        foreach (Transform slotTransform in inventoryPanel.transform)
        {
            slot slot = slotTransform.GetComponent<slot>();
            if (slot.currentItem != null)
            {
                Item item = slot.currentItem.GetComponent<Item>();
                if (item != null)
                {
                    itemCountCache[item.Id] = itemCountCache.GetValueOrDefault(item.Id, 0) + item.quantity;
                }
                else
                {
                    itemCountCache[item.Id] = 1;
                }
            }
        }
        OnInventoryChanged?.Invoke();
    }

    public Dictionary<int, int> GetItemCounts() => itemCountCache;

    private void Awake()
    {
        if(Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public bool AddItem(GameObject itemPrefab)
    {
        Item itemToAdd = itemPrefab.GetComponent<Item>();
        if (itemToAdd == null) return false;

        foreach (Transform slotTransform in inventoryPanel.transform)
        {
            slot slot = slotTransform.GetComponent<slot>();
            if (slot.currentItem != null && slot != null)
            {
                Item slotItem = slot.currentItem.GetComponent<Item>();
                if (slotItem != null && slotItem.Id == itemToAdd.Id)
                {
                    slotItem.AddToStack();
                    ReBuildItemCounts();
                    return true;
                }
            }
        }

        foreach (Transform slotTransform in inventoryPanel.transform)
        {
            slot slot = slotTransform.GetComponent<slot>();
            if (slot.currentItem == null && slot != null)
            {
                GameObject newItem= Instantiate(itemPrefab, slot.transform);
                newItem.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
                slot.currentItem = newItem;
                ReBuildItemCounts();
                return true;
            }
        }
        Debug.Log("Inventory is full, cannot add item.");
        return false;
    }

    public List<inventorySaveData> GetInventoryItems()
    {
        List<inventorySaveData> invData = new List<inventorySaveData>();
        foreach (Transform slotTransform in inventoryPanel.transform)
        {
            slot slot = slotTransform.GetComponent<slot>();
            if (slot.currentItem != null)
            {
                Item item = slot.currentItem.GetComponent<Item>();
                invData.Add(new inventorySaveData 
                { 
                    itemId = item.Id, 
                    slotIndex = slotTransform.GetSiblingIndex(), 
                    quantity = item.quantity 
                });
            }
        }
        return invData;
    }

    public void SetInventoryItems(List<inventorySaveData> inventorySaveData) 
    {
        foreach (Transform child in inventoryPanel.transform)
        {
            Destroy(child.gameObject);
        }
        for (int i = 0;i < slotCount; i++)
        {
           Instantiate(slotPrefab, inventoryPanel.transform);
        }
        foreach (inventorySaveData data in inventorySaveData)
        {
            if (data.slotIndex < slotCount)
            {
                slot slot = inventoryPanel.transform.GetChild(data.slotIndex).GetComponent<slot>();
                GameObject itemPrefab = itemDictionary.GetItemPrefab(data.itemId);
                if (itemPrefab != null)
                {
                    GameObject item = Instantiate(itemPrefab, slot.transform);
                    item.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;

                    Item itemComponent = item.GetComponent<Item>();
                    if (itemComponent != null && data.quantity > 1)
                    {
                        itemComponent.quantity = data.quantity;
                        itemComponent.UpdateQuantityDisplay();
                    }

                    slot.currentItem = item;
                }
            }
        }
        ReBuildItemCounts();
    }
}
