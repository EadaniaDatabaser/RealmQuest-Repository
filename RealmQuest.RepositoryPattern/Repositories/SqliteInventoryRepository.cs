using Microsoft.Data.Sqlite;

public class SqliteInventoryRepository : IInventoryRepository
{
    private readonly string connectionString;

    public SqliteInventoryRepository(string connectionString)
    {
        this.connectionString = connectionString;
    }

    public List<InventoryEntry> GetInventory(long characterId)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT i.ItemID, i.Name, i.Description, i.Rarity, i.SellPrice, ci.Quantity
            FROM CharacterItem AS ci
            JOIN ItemType AS i ON i.ItemID = ci.ItemID
            WHERE ci.CharacterID = @characterId
            ORDER BY i.ItemID;
            """;
        command.Parameters.AddWithValue("@characterId", characterId);

        using var reader = command.ExecuteReader();
        var inventory = new List<InventoryEntry>();
        while (reader.Read())
        {
            inventory.Add(new InventoryEntry
            {
                Item = new ItemType
                {
                    ItemID = reader.GetInt64(0),
                    Name = reader.GetString(1),
                    Description = reader.GetString(2),
                    Rarity = reader.GetString(3),
                    SellPrice = reader.GetInt32(4)
                },
                Quantity = reader.GetInt32(5)
            });
        }

        return inventory;
    }

    public bool SellItem(long characterId, long itemId)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        using var reduceQuantity = connection.CreateCommand();
        reduceQuantity.Transaction = transaction;
        reduceQuantity.CommandText = """
            UPDATE CharacterItem
            SET Quantity = Quantity - 1
            WHERE CharacterID = @characterId AND ItemID = @itemId AND Quantity >= 2;
            """;
        reduceQuantity.Parameters.AddWithValue("@characterId", characterId);
        reduceQuantity.Parameters.AddWithValue("@itemId", itemId);

        if (reduceQuantity.ExecuteNonQuery() != 1)
        {
            transaction.Rollback();
            return false;
        }

        using var addGold = connection.CreateCommand();
        addGold.Transaction = transaction;
        addGold.CommandText = """
            UPDATE Character
            SET Gold = Gold + (SELECT SellPrice FROM ItemType WHERE ItemID = @itemId)
            WHERE CharacterID = @characterId;
            """;
        addGold.Parameters.AddWithValue("@characterId", characterId);
        addGold.Parameters.AddWithValue("@itemId", itemId);

        if (addGold.ExecuteNonQuery() != 1)
        {
            transaction.Rollback();
            return false;
        }

        // Hvis en kommando kaster en exception, ruller using transaktionen tilbage ved frigivelse.
        transaction.Commit();
        return true;
    }

    public long GetGold(long characterId)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Gold FROM Character WHERE CharacterID = @characterId;";
        command.Parameters.AddWithValue("@characterId", characterId);
        return (long)command.ExecuteScalar()!;
    }
}
