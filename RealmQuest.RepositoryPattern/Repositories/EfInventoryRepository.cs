using Microsoft.EntityFrameworkCore;

public class EfInventoryRepository : IInventoryRepository
{
    public List<InventoryEntry> GetInventory(long characterId)
    {
        using var context = new RealmQuestContext();
        return context.CharacterItem
            .Where(entry => entry.CharacterID == characterId)
            .OrderBy(entry => entry.ItemID)
            .Select(entry => new InventoryEntry
            {
                Item = entry.Item,
                Quantity = entry.Quantity
            })
            .ToList();
    }

    public bool SellItem(long characterId, long itemId)
    {
        using var context = new RealmQuestContext();
        using var transaction = context.Database.BeginTransaction();

        CharacterItem? entry = context.CharacterItem
            .Include(entry => entry.Item)
            .FirstOrDefault(entry => entry.CharacterID == characterId && entry.ItemID == itemId);
        if (entry is null || entry.Quantity < 2)
        {
            return false;
        }

        Character? character = context.Character.Find(characterId);
        if (character is null)
        {
            return false;
        }

        entry.Quantity--;
        character.Gold += entry.Item.SellPrice;

        // Gem begge ændringer samlet. Transaktionen dækker også opslagene før salget.
        context.SaveChanges();
        transaction.Commit();
        return true;
    }

    public long GetGold(long characterId)
    {
        using var context = new RealmQuestContext();
        return context.Character
            .Where(character => character.CharacterID == characterId)
            .Select(character => character.Gold)
            .Single();
    }
}
