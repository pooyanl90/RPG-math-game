using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.EventSystems;

public class itemDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    Transform originalParent;
    CanvasGroup canvasGroup;
    public float minDropDistance = 0.5f;
    public float maxDropDistance = 1f;

    private inventoryControler inventoryControler;

    void Start()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        inventoryControler = inventoryControler.Instance;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        originalParent = transform.parent;
        transform.SetParent(transform.root);
        canvasGroup.blocksRaycasts = false;
        canvasGroup.alpha = 0.6f;
    }

    public void OnDrag(PointerEventData eventData)
    {
        transform.position = eventData.position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        canvasGroup.blocksRaycasts = true;
        canvasGroup.alpha = 1f;

        slot originalSlot = originalParent.GetComponent<slot>();

        slot droopSlot = eventData.pointerEnter?.GetComponent<slot>();
        if (droopSlot == null && eventData.pointerEnter != null)
        {
            droopSlot = eventData.pointerEnter.GetComponentInParent<slot>();
        }

        if (droopSlot == originalSlot)
        {
            transform.SetParent(originalParent);
            GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
            return;
        }

        if (droopSlot != null)
        {
            // ترکیب مرحله ۱ در کوله‌پشتی: بطری آب روی بشکه (پر کردن بشکه) یا کلاغ روی بشکه (پایان مرحله).
            Item draggedForCombine = GetComponent<Item>();
            Item targetForCombine = droopSlot.currentItem != null
                ? droopSlot.currentItem.GetComponent<Item>()
                : null;
            Stage1Controller stageForCombine = Stage1Controller.Instance;
            if (stageForCombine != null && draggedForCombine != null && targetForCombine != null &&
                stageForCombine.IsBackpackCombineAttempt(draggedForCombine.Id, targetForCombine.Id))
            {
                transform.SetParent(originalParent);
                GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
                if (originalSlot != null) originalSlot.currentItem = gameObject;

                if (stageForCombine.TryBackpackCombine(draggedForCombine.Id, droopSlot.currentItem))
                {
                    originalSlot.currentItem = null;
                    Destroy(gameObject);
                    inventoryControler?.ReBuildItemCounts();
                }
                return;
            }

            if (droopSlot.currentItem != null)
            {
                Item draggedItem = GetComponent<Item>();
                Item targetItem = droopSlot.currentItem.GetComponent<Item>();

                if (draggedItem.Id == targetItem.Id)
                {
                    targetItem.AddToStack(draggedItem.quantity);
                    originalSlot.currentItem = null;
                    Destroy(gameObject);
                }
                else
                {
                    droopSlot.currentItem.transform.SetParent(originalSlot.transform);
                    originalSlot.currentItem = droopSlot.currentItem;
                    droopSlot.currentItem.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;

                    transform.SetParent(droopSlot.transform);
                    droopSlot.currentItem = gameObject;
                    GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
                }
            }
            else
            {
                originalSlot.currentItem = null;
                transform.SetParent(droopSlot.transform);
                droopSlot.currentItem = gameObject;
                GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
            }
        }
        else if (IsStage1ItemDraggedOut())
        {
            // آیتم مرحله ۱ (کلاغ/بشکه/بطری آب) روی زمین نمی‌افتد: برمی‌گردد سر اسلاتش و
            // Stage1Controller با پیام راهنما می‌دهد که باید روی بشکه کشیده شود.
            transform.SetParent(originalParent);
            GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
            if (originalSlot != null) originalSlot.currentItem = gameObject;

            Item stageItem = GetComponent<Item>();
            Stage1Controller.Instance.HandleStageItemDraggedOut(stageItem.Id);
        }
        else if (!IsWithInInventory(eventData.position))
        {
            DropItem(originalSlot);
        }
        else
        {
            transform.SetParent(originalParent);
            GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
        }

        if (droopSlot != null)
        {
            inventoryControler?.ReBuildItemCounts();
        }
    }

    /// <summary>آیا آیتم درگ‌شده، آیتم مرحله ۱ است که نباید روی زمین رها شود؟</summary>
    bool IsStage1ItemDraggedOut()
    {
        if (Stage1Controller.Instance == null) return false;

        Item item = GetComponent<Item>();
        return item != null && Stage1Controller.Instance.IsStage1Item(item.Id);
    }

    bool IsWithInInventory(Vector2 mousePosition)
    {
        RectTransform inventoryRect = originalParent.parent.GetComponent<RectTransform>();
        return RectTransformUtility.RectangleContainsScreenPoint(inventoryRect, mousePosition);
    }

    void DropItem(slot originalSlot)
    {
        Item item = GetComponent<Item>();
        int quantity = item.quantity;

        if (quantity > 1)
        {
            item.RemoveFromStack();

            transform.SetParent(originalParent);
            GetComponent<RectTransform>().anchoredPosition = Vector2.zero;

            quantity = 1;
        }
        else
        {
            originalSlot.currentItem = null;
        }
        Transform playerTransform = GameObject.FindGameObjectWithTag("Player")?.transform;
        if (playerTransform == null)
        {
            Debug.LogError("Missing 'Player' tag");
            return;
        }

        Vector2 dropOffset = Random.insideUnitCircle.normalized * Random.Range(minDropDistance, maxDropDistance);
        Vector2 dropPosition = (Vector2)playerTransform.position + dropOffset;

        GameObject dropItem = Instantiate(gameObject, dropPosition, Quaternion.identity);
        Item droppedItem = dropItem.GetComponent<Item>();
        droppedItem.quantity = 1;
        dropItem.GetComponent<BounceEffect>()?.StartBounce();

        if (quantity <= 1 && originalSlot.currentItem == null)
        {
            Destroy(gameObject);
        }

        inventoryControler.Instance?.ReBuildItemCounts();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right)
        {
            SplitStack();
        }
    }

    private void SplitStack()
    {
        Item item = GetComponent<Item>();
        if (item == null || item.quantity <= 1) return;

        int spilitAmount = item.quantity / 2;
        if (spilitAmount <= 0 || inventoryControler == null) return;

        item.RemoveFromStack(spilitAmount);

        GameObject newItem = item.CloneItem(spilitAmount);
        if (newItem == null)
        {
            item.AddToStack(spilitAmount);
            return;
        }

        foreach (Transform slotTransform in inventoryControler.inventoryPanel.transform)
        {
            slot slot = slotTransform.GetComponent<slot>();
            if (slot != null && slot.currentItem == null)
            {
                slot.currentItem = newItem;
                newItem.transform.SetParent(slot.transform);
                newItem.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
                inventoryControler.ReBuildItemCounts();
                return;
            }
        }

        item.AddToStack(spilitAmount);
        Destroy(newItem);
    }
}