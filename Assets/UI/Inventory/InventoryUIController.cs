using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public class InventoryUIController : MonoBehaviour
{
    private VisualElement inventoryPanel;
    private VisualElement slotsContainer;
    private PlayerControls playerControls;

    private void Awake()
    {
        playerControls = new PlayerControls();
        playerControls.Gameplay.Inventory.performed += ToggleInventory;
    }

    private void OnEnable()
    {
        var root = GetComponent<UIDocument>()?.rootVisualElement;
        if (root == null)
        {
            Debug.LogError("UIDocument or rootVisualElement not found!");
            return;
        }

        if (SoundManager.Instance != null)
            SoundManager.Instance.InstallUiClickSfx(root);

        inventoryPanel = root.Q<VisualElement>("inventory-panel");
        slotsContainer = root.Q<VisualElement>("slots-container");

        playerControls.Gameplay.Enable();

        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged += UpdateUI;
            UpdateUI();
        }
        else
        {
            Debug.LogWarning("InventoryManager.Instance is null in OnEnable()");
        }
    }

    private void OnDisable()
    {
        playerControls.Gameplay.Disable();

        if (InventoryManager.Instance != null)
            InventoryManager.Instance.OnInventoryChanged -= UpdateUI;
    }

    private void OnDestroy()
    {
        if (playerControls != null)
        {
            playerControls.Gameplay.Inventory.performed -= ToggleInventory;
            playerControls.Dispose();
        }
    }

    private void ToggleInventory(InputAction.CallbackContext context)
    {
        if (inventoryPanel == null) return;

        bool isVisible = inventoryPanel.style.display == DisplayStyle.Flex;
        inventoryPanel.style.display = isVisible ? DisplayStyle.None : DisplayStyle.Flex;
    }

    private void UpdateUI()
    {
        if (slotsContainer == null) return;
        slotsContainer.Clear();

        if (InventoryManager.Instance == null || InventoryManager.Instance.Slots == null) return;

        var slots = InventoryManager.Instance.Slots;
        int total = Mathf.Max(0, InventoryManager.Instance.InventorySize);

        for (int i = 0; i < total; i++)
        {
            InventorySlot inventorySlot = i < slots.Count ? slots[i] : null;

            VisualElement slot = new VisualElement();
            slot.AddToClassList("inventory-slot");

            if (inventorySlot != null && inventorySlot.item != null)
            {
                if (inventorySlot.item.icon != null)
                    slot.style.backgroundImage = new StyleBackground(inventorySlot.item.icon.texture);

                if (inventorySlot.item.isStackable && inventorySlot.quantity > 1)
                {
                    Label quantityLabel = new Label(inventorySlot.quantity.ToString());
                    quantityLabel.AddToClassList("slot-quantity-label");
                    slot.Add(quantityLabel);
                }
            }

            slotsContainer.Add(slot);
        }
    }
}
