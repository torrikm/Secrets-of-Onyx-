public class InventorySlot
{
    public ItemData item;
    public int quantity;

    public InventorySlot(ItemData item, int quantity)
    {
        this.item = item;
        this.quantity = quantity;
    }

    public void AddQuantity(int amount) => quantity += amount;
    public void RemoveQuantity(int amount) => quantity -= amount;
}
