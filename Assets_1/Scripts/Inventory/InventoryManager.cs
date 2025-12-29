using System;
using System.Collections.Generic;
using UnityEngine;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance { get; private set; }

    public event Action OnInventoryChanged;

    [Header("Settings")]
    [SerializeField] private int inventorySize = 12;

    [Header("Database")]
    [SerializeField] private List<ItemData> allItemsDatabase = new List<ItemData>();

    private List<InventorySlot> slots = new List<InventorySlot>();

    public IReadOnlyList<InventorySlot> Slots => slots;
    public int InventorySize => inventorySize;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        if (SaveManager.Instance != null)
        {
            LoadFromSave();
            SaveManager.Instance.OnGameLoaded += LoadFromSave;
        }
    }

    private void OnDestroy()
    {
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.OnGameLoaded -= LoadFromSave;
        }
    }

    private void LoadFromSave()
    {
        slots.Clear();
        if (SaveManager.Instance == null || SaveManager.Instance.Data == null) return;

        foreach (var record in SaveManager.Instance.Data.inventory)
        {
            var item = allItemsDatabase.Find(x => x.id == record.itemId);
            if (item != null)
            {
                slots.Add(new InventorySlot(item, record.quantity));
            }
        }
        OnInventoryChanged?.Invoke();
        Debug.Log("[InventoryManager] Loaded from save.");
    }

    private void SaveToManager()
    {
        if (SaveManager.Instance == null) return;

        SaveManager.Instance.Data.inventory.Clear();
        foreach (var slot in slots)
        {
            if (slot.item != null)
            {
                SaveManager.Instance.Data.inventory.Add(new InventoryItemRecord
                {
                    itemId = slot.item.id,
                    quantity = slot.quantity
                });
            }
        }
        SaveManager.Instance.SaveGame();
    }

    public bool AddItem(ItemData item)
    {
        if (item == null) return false;

        bool changed = false;

        if (item.isStackable)
        {
            foreach (var slot in slots)
            {
                if (slot.item == item && slot.quantity < item.maxStackSize)
                {
                    slot.AddQuantity(1);
                    changed = true;
                    // Optimization: We could return here if we don't want to handle overflow to new slots immediately, 
                    // but typically we just add one.
                    break; 
                }
            }
        }

        if (!changed)
        {
            if (slots.Count < inventorySize)
            {
                slots.Add(new InventorySlot(item, 1));
                changed = true;
            }
            else
            {
                Debug.Log("Инвентарь полон!");
                return false;
            }
        }

        if (changed)
        {
            OnInventoryChanged?.Invoke();
            SaveToManager();
            return true;
        }

        return false;
    }

    public bool RemoveItem(ItemData item)
    {
        if (item == null) return false;

        for (int i = slots.Count - 1; i >= 0; i--)
        {
            if (slots[i].item == item)
            {
                slots[i].RemoveQuantity(1);

                if (slots[i].quantity <= 0)
                {
                    slots.RemoveAt(i);
                }

                OnInventoryChanged?.Invoke();
                SaveToManager();
                return true;
            }
        }

        Debug.LogWarning("Предмет не найден в инвентаре: " + item.itemName);
        return false;
    }

    public bool HasItem(ItemData item, int count = 1)
    {
        if (item == null) return false;

        int total = 0;
        foreach (var slot in slots)
        {
            if (slot.item == item)
            {
                total += slot.quantity;
                if (total >= count) return true;
            }
        }
        return false;
    }
}
