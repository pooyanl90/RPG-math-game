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

    private HotbarController hotbarController;

    /// <summary>پنل هات‌بار (اگر پیدا شود)؛ آیتم‌های داخل هات‌بار هم جزو دارایی بازیکن حساب می‌شوند.</summary>
    private GameObject GetHotbarPanel()
    {
        if (hotbarController == null)
        {
            hotbarController = FindFirstObjectByType<HotbarController>();
        }
        return hotbarController != null ? hotbarController.hotbarPanel : null;
    }

    /// <summary>همهٔ پنل‌هایی که آیتم در آن‌ها نگهداری می‌شود: اینونتوری و هات‌بار.</summary>
    private IEnumerable<GameObject> GetItemPanels()
    {
        if (inventoryPanel != null) yield return inventoryPanel;

        GameObject hotbarPanel = GetHotbarPanel();
        if (hotbarPanel != null && hotbarPanel != inventoryPanel) yield return hotbarPanel;
    }

    //Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        itemDictionary = FindFirstObjectByType<ItemDictionary>();
        ReBuildItemCounts();
    }

    public void ReBuildItemCounts()
    {
        itemCountCache.Clear();

        // هم اینونتوری و هم هات‌بار شمرده می‌شوند تا آیتمی که بازیکن به هات‌بار کشیده
        // (مثل کلاغ مرحله ۱) گم‌شده حساب نشود.
        foreach (GameObject panel in GetItemPanels())
        {
            foreach (Transform slotTransform in panel.transform)
            {
                slot slot = slotTransform.GetComponent<slot>();
                if (slot == null || slot.currentItem == null) continue;

                Item item = slot.currentItem.GetComponent<Item>();
                if (item != null)
                {
                    itemCountCache[item.Id] = itemCountCache.GetValueOrDefault(item.Id, 0) + item.quantity;
                }
                else
                {
                    Debug.LogWarning("ReBuildItemCounts: یک اسلات آیتمی بدون کامپوننت Item دارد و نادیده گرفته شد.");
                }
            }
        }
        OnInventoryChanged?.Invoke();
    }

    public Dictionary<int, int> GetItemCounts() => itemCountCache;

    private void Awake()
    {
        if (Instance != null && Instance != this)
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
            if (slot != null && slot.currentItem != null)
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
            if (slot != null && slot.currentItem == null)
            {
                GameObject newItem = Instantiate(itemPrefab, slot.transform);
                newItem.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
                slot.currentItem = newItem;
                ReBuildItemCounts();
                return true;
            }
        }
        Debug.Log("Inventory is full, cannot add item.");
        return false;
    }

    /// <summary>
    /// حذف تعدادی آیتم از اینونتوری بر اساس Id (برای مصرف کردن آیتم؛ مثلاً گذاشتن بشکه
    /// یا انداختن کلاغ داخل بشکه در مرحله ۱). اگر تعداد کافی آیتم نباشد، چیزی حذف نمی‌شود
    /// و false برمی‌گردد. هم اینونتوری و هم هات‌بار جستجو می‌شوند.
    /// </summary>
    public bool RemoveItemById(int itemId, int amount = 1)
    {
        if (amount <= 0) return true;

        int totalCount = 0;
        foreach (GameObject panel in GetItemPanels())
        {
            foreach (Transform slotTransform in panel.transform)
            {
                slot slot = slotTransform.GetComponent<slot>();
                if (slot == null || slot.currentItem == null) continue;

                Item item = slot.currentItem.GetComponent<Item>();
                if (item != null && item.Id == itemId)
                {
                    totalCount += item.quantity;
                }
            }
        }

        if (totalCount < amount) return false;

        int remaining = amount;
        foreach (GameObject panel in GetItemPanels())
        {
            if (remaining <= 0) break;

            foreach (Transform slotTransform in panel.transform)
            {
                if (remaining <= 0) break;

                slot slot = slotTransform.GetComponent<slot>();
                if (slot == null || slot.currentItem == null) continue;

                Item item = slot.currentItem.GetComponent<Item>();
                if (item == null || item.Id != itemId) continue;

                int removed = item.RemoveFromStack(remaining);
                remaining -= removed;

                if (item.quantity <= 0)
                {
                    Destroy(slot.currentItem);
                    slot.currentItem = null;
                }
            }
        }

        ReBuildItemCounts();
        return true;
    }

    public List<inventorySaveData> GetInventoryItems()
    {
        List<inventorySaveData> invData = new List<inventorySaveData>();
        foreach (Transform slotTransform in inventoryPanel.transform)
        {
            slot slot = slotTransform.GetComponent<slot>();
            if (slot != null && slot.currentItem != null)
            {
                Item item = slot.currentItem.GetComponent<Item>();
                if (item == null) continue;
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
        for (int i = 0; i < slotCount; i++)
        {
            Instantiate(slotPrefab, inventoryPanel.transform);
        }
        if (inventorySaveData == null)
        {
            ReBuildItemCounts();
            return;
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