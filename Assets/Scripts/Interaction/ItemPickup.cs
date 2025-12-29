using UnityEngine;

public class ItemPickup : MonoBehaviour, IInteractable
{
    [SerializeField] private ItemData itemData;
    [SerializeField] private string uniqueItemId; // Уникальный ID для предмета
    [SerializeField] private PickupGlow pickupGlow;

    private void Awake()
    {
        // Если ID не задан, используем имя префаба + позицию
        if (string.IsNullOrEmpty(uniqueItemId))
        {
            uniqueItemId = $"{itemData?.itemName ?? "Unknown"}_{transform.position.x:F1}_{transform.position.y:F1}_{transform.position.z:F1}";
        }

        // Проверяем, не подобран ли уже этот предмет
        if (IsItemCollected())
        {
            Destroy(gameObject);
            return;
        }

        bool hasTriggerCollider = false;
        var colliders = GetComponents<Collider>();
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null && colliders[i].isTrigger)
            {
                hasTriggerCollider = true;
                break;
            }
        }

        if (!hasTriggerCollider)
            Debug.LogWarning($"[ItemPickup] {name}: не найден Trigger Collider. Добавь SphereCollider и включи IsTrigger для радиуса подбора.");

        // Авто-добавляем свечение на предмет, если его ещё нет
        if (pickupGlow == null)
        {
            pickupGlow = GetComponent<PickupGlow>();
            if (pickupGlow == null)
                pickupGlow = gameObject.AddComponent<PickupGlow>();
        }
    }

    private bool IsItemCollected()
    {
        if (SaveManager.Instance == null || SaveManager.Instance.Data == null || string.IsNullOrEmpty(uniqueItemId))
            return false;

        return SaveManager.Instance.Data.collectedItemIds.Contains(uniqueItemId);
    }

    private void MarkItemAsCollected()
    {
        if (SaveManager.Instance == null || SaveManager.Instance.Data == null || string.IsNullOrEmpty(uniqueItemId))
            return;

        if (!SaveManager.Instance.Data.collectedItemIds.Contains(uniqueItemId))
        {
            SaveManager.Instance.Data.collectedItemIds.Add(uniqueItemId);
            SaveManager.Instance.SaveGame();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        var detector = other.GetComponentInParent<InteractionDetector>();
        if (detector == null) return;

        detector.RegisterProximity(this);
    }

    private void OnTriggerExit(Collider other)
    {
        var detector = other.GetComponentInParent<InteractionDetector>();
        if (detector == null) return;

        detector.UnregisterProximity(this);
    }

    public string GetInteractText()
    {
        if (itemData == null) return string.Empty;
        return "Подобрать " + itemData.itemName;
    }

    public void Interact()
    {
        if (itemData == null || InventoryManager.Instance == null) return;

        if (InventoryManager.Instance.AddItem(itemData))
        {
            MarkItemAsCollected();
            Destroy(gameObject);
        }
    }
}
