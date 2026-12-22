public interface IInventoryRepository
{
    List<InventoryEntry> GetInventory(long characterId);
    bool SellItem(long characterId, long itemId);
    long GetGold(long characterId);
}
