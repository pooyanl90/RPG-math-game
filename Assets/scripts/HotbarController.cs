using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class HotbarController : MonoBehaviour
{
    public GameObject hotbarPanel;
    public GameObject slotPrefab;
    public int slotCount = 10;

    private ItemDictionary itemDictionary;
    private Key[] hotbarKeys;

    private void Awake()
    {
        itemDictionary = FindFirstObjectByType<ItemDictionary>();
        hotbarKeys = new Key[slotCount];
        for (int i = 0; i < slotCount; i++)
        {
            hotbarKeys[i] = i < 9 ? (Key)((int)Key.Digit1 + i) : Key.Digit0;
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current == null) return;
        for (int i = 0; i < slotCount; i++)
        {
            if (Keyboard.current[hotbarKeys[i]].wasPressedThisFrame)
            {
                UseItemInSlot(i);
            }
        }
    }

    void UseItemInSlot(int index)
    {
        if (hotbarPanel == null || index < 0 || index >= hotbarPanel.transform.childCount) return;
        slot slot = hotbarPanel.transform.GetChild(index).GetComponent<slot>();
        if (slot != null && slot.currentItem != null)
        {
            Item item = slot.currentItem.GetComponent<Item>();
            item?.UseItem();
        }
    }

    public List<inventorySaveData> GetHotbarItems()
    {
        List<inventorySaveData> hotbarData = new List<inventorySaveData>();
        foreach (Transform slotTransform in hotbarPanel.transform)
        {
            slot slot = slotTransform.GetComponent<slot>();
            if (slot != null && slot.currentItem != null)
            {
                Item item = slot.currentItem.GetComponent<Item>();
                if (item == null) continue;
                hotbarData.Add(new inventorySaveData
                {
                    itemId = item.Id,
                    slotIndex = slotTransform.GetSiblingIndex(),
                    quantity = item.quantity
                });
            }
        }
        return hotbarData;
    }

    public void SetHotbarItems(List<inventorySaveData> inventorySaveData)
    {
        foreach (Transform child in hotbarPanel.transform)
        {
            Destroy(child.gameObject);
        }
        for (int i = 0; i < slotCount; i++)
        {
            Instantiate(slotPrefab, hotbarPanel.transform);
        }
        if (inventorySaveData != null)
        {
            foreach (inventorySaveData data in inventorySaveData)
            {
                if (data.slotIndex >= 0 && data.slotIndex < slotCount)
                {
                    slot slot = hotbarPanel.transform.GetChild(data.slotIndex).GetComponent<slot>();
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
        }
        inventoryControler.Instance?.ReBuildItemCounts();
    }
}
