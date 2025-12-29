using UnityEngine;

[CreateAssetMenu(fileName = "New Item", menuName = "Inventory/Item Data")]
public class ItemData : ScriptableObject
{
    [Header("Info")]
    public string id; // Unique ID for saving
    public string itemName;
    [TextArea(2, 5)]
    public string description;
    public Sprite icon;

    [Header("Settings")]
    public bool isStackable;
    public int maxStackSize = 1;

    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            id = System.Guid.NewGuid().ToString();
        }
    }
}
