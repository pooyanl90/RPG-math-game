using System;
using UnityEngine;

public class Chest : MonoBehaviour, IIntractable
{
    public bool IsOpened { get; private set; }
    public string ChestId { get; private set; }
    public GameObject itemPrefab;
    public Sprite openedSprite;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        ChestId ??= GlobalHelper.GenerateUniqueId(gameObject);
    }
    public bool CanIntract()
    {
        return !IsOpened;
    }

    public void Intract()
    {
        if (!CanIntract()) return;
        OpenChest();
    }
    
    private void OpenChest()
    {
        SetOpened(true);
        if (itemPrefab)
        {
            GameObject droppedItem = Instantiate(itemPrefab, transform.position + Vector3.down, Quaternion.identity);
            droppedItem.GetComponent<BounceEffect>()?.StartBounce();
        }
    }

    public void SetOpened(bool opened)
    {
        if (IsOpened = opened)
        {
            GetComponent<SpriteRenderer>().sprite = openedSprite;
        }
    }
}
