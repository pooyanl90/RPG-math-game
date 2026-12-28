using UnityEngine;

public class PlayerItemCollector : MonoBehaviour
{
    private inventoryControler inventoryControler;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        inventoryControler = FindFirstObjectByType<inventoryControler>();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Item"))
        {
            Item item = collision.GetComponent<Item>();
            if (item != null && inventoryControler != null)
            {
                bool itemAdded = inventoryControler.AddItem(collision.gameObject);
                if (itemAdded)
                {
                    item.PickUp();
                    Destroy(collision.gameObject);
                }
            }
        }
    }
}
