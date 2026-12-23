using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

IPlayerRepository players = new EfPlayerRepository();
IInventoryRepository inventoryRepository = new EfInventoryRepository();

// Skift begge linjer ovenfor ud med dem her for at køre med ADO.NET på en frisk kopi.
// string path = Path.Combine(AppContext.BaseDirectory, "RealmQuest.db");
// string connectionString = $"Data Source={path};Mode=ReadWrite;Foreign Keys=True";
// IPlayerRepository players = new SqlitePlayerRepository(connectionString);
// IInventoryRepository inventoryRepository = new SqliteInventoryRepository(connectionString);

// Opgave 1 - Sammenlign en spiller med karakterer, en uden og et ukendt ID.
PrintPlayer(players.GetPlayerWithCharacters(1));
PrintPlayer(players.GetPlayerWithCharacters(5));
PrintPlayer(players.GetPlayerWithCharacters(-1));

// Opgave 2 - Vis Arins inventory, og beregn salgsværdien i C#.
long characterId = 1;
long potionId = 1;
long missingItemId = 3;
long lastItemId = 5;

Console.WriteLine("\nInventory: Arin");
List<InventoryEntry> inventory = inventoryRepository.GetInventory(characterId);
long totalValue = 0;
foreach (InventoryEntry entry in inventory)
{
    Console.WriteLine($"{entry.Quantity} x {entry.Item.Name}");
    totalValue += (long)entry.Quantity * entry.Item.SellPrice;
}

Console.WriteLine($"Samlet salgsværdi: {totalValue} Gold");

// Opgave 3 - Prøv et salg, og læs værdierne igen efter transaktionen.
TrySellItem(inventoryRepository, characterId, potionId);
TrySellItem(inventoryRepository, characterId, missingItemId);
TrySellItem(inventoryRepository, characterId, lastItemId);

Console.WriteLine("\nPlayer-CRUD");
var newPlayer = new Player
{
    Username = $"exercise_{Guid.NewGuid():N}",
    Email = $"exercise_{Guid.NewGuid():N}@example.com",
    CreatedDate = DateTime.Today.ToString("yyyy-MM-dd")
};

newPlayer.PlayerID = players.CreatePlayer(newPlayer);
Console.WriteLine($"Oprettet PlayerID: {newPlayer.PlayerID}");
Console.WriteLine($"Spillere i listen: {players.GetAllPlayers().Count}");

Player? savedPlayer = players.GetPlayerById(1);
if (savedPlayer is not null)
{
    string originalUsername = savedPlayer.Username;
    savedPlayer.Username = newPlayer.Username + "_renamed";
    Console.WriteLine($"Brugernavn i objektet: {savedPlayer.Username}");
    Console.WriteLine($"Brugernavn før UPDATE: {players.GetPlayerById(savedPlayer.PlayerID)?.Username}");
    Console.WriteLine($"Player opdateret: {players.UpdatePlayer(savedPlayer)}");
    Console.WriteLine($"Brugernavn efter UPDATE: {players.GetPlayerById(savedPlayer.PlayerID)?.Username}");

    savedPlayer.Username = originalUsername;
    players.UpdatePlayer(savedPlayer);
}

Console.WriteLine($"Player slettet: {players.DeletePlayer(newPlayer.PlayerID)}");
Console.WriteLine($"Opslag efter sletning giver null: {players.GetPlayerById(newPlayer.PlayerID) is null}");

static void PrintPlayer(Player? player)
{
    if (player is null)
    {
        Console.WriteLine("Spilleren blev ikke fundet.");
        return;
    }

    Console.WriteLine($"Player: {player.Username} ({player.Characters.Count} Characters)");
    foreach (Character character in player.Characters)
    {
        Console.WriteLine($"- {character.Name}, level {character.Level}");
    }
}

static void TrySellItem(IInventoryRepository inventory, long characterId, long itemId)
{
    int quantityBefore = GetQuantity(inventory, characterId, itemId);
    long goldBefore = inventory.GetGold(characterId);

    try
    {
        bool sold = inventory.SellItem(characterId, itemId);
        Console.WriteLine($"Salg af ItemID {itemId}: {sold}");
    }
    catch (DbUpdateException ex)
    {
        Console.WriteLine($"Salg af ItemID {itemId} fejlede: {ex.InnerException?.Message ?? ex.Message}");
    }
    catch (SqliteException ex)
    {
        Console.WriteLine($"Salg af ItemID {itemId} fejlede: {ex.Message}");
    }

    Console.WriteLine($"Quantity: {quantityBefore} -> {GetQuantity(inventory, characterId, itemId)}");
    Console.WriteLine($"Gold: {goldBefore} -> {inventory.GetGold(characterId)}");
}

static int GetQuantity(IInventoryRepository inventory, long characterId, long itemId)
{
    foreach (InventoryEntry entry in inventory.GetInventory(characterId))
    {
        if (entry.Item.ItemID == itemId)
        {
            return entry.Quantity;
        }
    }

    return 0;
}
