using Microsoft.Data.Sqlite;

// Del 1 - Player-CRUD og relationel mapping.
// Opret IPlayerRepository.cs og SqlitePlayerRepository.cs i Repositories/.
// Flyt først GetPlayerById og spillerens mapping. Kontrollér et kendt og et ukendt ID.
// Flyt derefter de øvrige CRUD-metoder og GetPlayerWithCharacters.

// Del 2 - Inventory og salg.
// Opret IInventoryRepository.cs og SqliteInventoryRepository.cs i Repositories/.
// Flyt GetInventory, SellItem og kontrolopslaget GetGold til SqliteInventoryRepository.
// De to UPDATE-kommandoer i SellItem skal dele forbindelse og transaktion.
// Kald først Commit, når begge opdateringer er lykkedes.

// Del 3 - Saml afhængighederne ved opstart.
// Opret begge SQLite-implementeringer her, og kald dem via interfacene.
// Valgfrit: Flyt omdøbning til Services/PlayerService.cs, og giv servicen
// et IPlayerRepository gennem constructoren.

// Del 4 - Sammenlign før og efter.
// Brug to friske kopier af den udleverede RealmQuest.db: én til førtesten og én til eftertesten.
// Genbrug ikke førtestens databasefil til eftertesten. Salget ændrer Quantity og Gold.
// Kør de samme scenarier på begge kopier, sammenlign konsoloutputtet,
// og kontrollér de databasefiler, som programmet faktisk brugte, i DB Browser.

// Opgave 1 - Sammenlign en spiller med karakterer, en uden og et ukendt ID.
PrintPlayer(GetPlayerWithCharacters(1));
PrintPlayer(GetPlayerWithCharacters(5));
PrintPlayer(GetPlayerWithCharacters(-1));

// Opgave 2 - Vis Arins inventory, og beregn salgsværdien i C#.
long characterId = 1;
long potionId = 1;
long missingItemId = 3;
long lastItemId = 5;

Console.WriteLine("\nInventory: Arin");
List<InventoryEntry> inventory = GetInventory(characterId);
long totalValue = 0;
foreach (InventoryEntry entry in inventory)
{
    Console.WriteLine($"{entry.Quantity} x {entry.Item.Name}");
    totalValue += (long)entry.Quantity * entry.Item.SellPrice;
}

Console.WriteLine($"Samlet salgsværdi: {totalValue} Gold");

// Opgave 3 - Prøv et salg, og læs værdierne igen efter transaktionen.
TrySellItem(characterId, potionId);
TrySellItem(characterId, missingItemId);
TrySellItem(characterId, lastItemId);

Console.WriteLine("\nPlayer-CRUD");
var newPlayer = new Player
{
    Username = $"exercise_{Guid.NewGuid():N}",
    Email = $"exercise_{Guid.NewGuid():N}@example.com",
    CreatedDate = DateTime.Today.ToString("yyyy-MM-dd")
};

newPlayer.PlayerID = CreatePlayer(newPlayer);
Console.WriteLine($"Oprettet PlayerID: {newPlayer.PlayerID}");
Console.WriteLine($"Spillere i listen: {GetAllPlayers().Count}");

Player? savedPlayer = GetPlayerById(newPlayer.PlayerID);
if (savedPlayer is not null)
{
    savedPlayer.Username = $"updated_{newPlayer.PlayerID}";
    Console.WriteLine($"Brugernavn i objektet: {savedPlayer.Username}");
    Console.WriteLine($"Brugernavn før UPDATE: {GetPlayerById(savedPlayer.PlayerID)?.Username}");
    Console.WriteLine($"Player opdateret: {UpdatePlayer(savedPlayer)}");
    Console.WriteLine($"Brugernavn efter UPDATE: {GetPlayerById(savedPlayer.PlayerID)?.Username}");
}

Console.WriteLine($"Player slettet: {DeletePlayer(newPlayer.PlayerID)}");
Console.WriteLine($"Opslag efter sletning giver null: {GetPlayerById(newPlayer.PlayerID) is null}");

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

static Player? GetPlayerWithCharacters(long playerId)
{
    Player? player = GetPlayerById(playerId);
    if (player is null)
    {
        return null;
    }

    using var connection = new SqliteConnection(GetConnectionString());
    connection.Open();

    using var command = connection.CreateCommand();
    command.CommandText = """
        SELECT CharacterID, Name, Level
        FROM Character
        WHERE PlayerID = @playerId
        ORDER BY CharacterID;
        """;
    command.Parameters.AddWithValue("@playerId", playerId);

    using var reader = command.ExecuteReader();
    while (reader.Read())
    {
        player.Characters.Add(new Character
        {
            CharacterID = reader.GetInt64(0),
            Name = reader.GetString(1),
            Level = reader.GetInt32(2)
        });
    }

    return player;
}

static List<InventoryEntry> GetInventory(long characterId)
{
    using var connection = new SqliteConnection(GetConnectionString());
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

static bool SellItem(long characterId, long itemId)
{
    using var connection = new SqliteConnection(GetConnectionString());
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

static void TrySellItem(long characterId, long itemId)
{
    int quantityBefore = GetQuantity(characterId, itemId);
    long goldBefore = GetGold(characterId);

    try
    {
        bool sold = SellItem(characterId, itemId);
        Console.WriteLine($"Salg af ItemID {itemId}: {sold}");
    }
    catch (SqliteException ex)
    {
        Console.WriteLine($"Salg af ItemID {itemId} fejlede: {ex.Message}");
    }

    Console.WriteLine($"Quantity: {quantityBefore} -> {GetQuantity(characterId, itemId)}");
    Console.WriteLine($"Gold: {goldBefore} -> {GetGold(characterId)}");
}

static int GetQuantity(long characterId, long itemId)
{
    foreach (InventoryEntry entry in GetInventory(characterId))
    {
        if (entry.Item.ItemID == itemId)
        {
            return entry.Quantity;
        }
    }

    return 0;
}

static long GetGold(long characterId)
{
    using var connection = new SqliteConnection(GetConnectionString());
    connection.Open();

    using var command = connection.CreateCommand();
    command.CommandText = "SELECT Gold FROM Character WHERE CharacterID = @characterId;";
    command.Parameters.AddWithValue("@characterId", characterId);
    return (long)command.ExecuteScalar()!;
}

static List<Player> GetAllPlayers()
{
    using var connection = new SqliteConnection(GetConnectionString());
    connection.Open();

    using var command = connection.CreateCommand();
    command.CommandText = "SELECT PlayerID, Username, Email, CreatedDate FROM Player ORDER BY PlayerID;";

    using var reader = command.ExecuteReader();
    var players = new List<Player>();
    while (reader.Read())
    {
        players.Add(ReadPlayer(reader));
    }

    return players;
}

static Player ReadPlayer(SqliteDataReader reader)
{
    return new Player
    {
        PlayerID = reader.GetInt64(0),
        Username = reader.GetString(1),
        Email = reader.GetString(2),
        CreatedDate = reader.GetString(3)
    };
}

static string GetConnectionString()
{
    string databasePath = Path.Combine(AppContext.BaseDirectory, "RealmQuest.db");

    var builder = new SqliteConnectionStringBuilder
    {
        DataSource = databasePath,
        Mode = SqliteOpenMode.ReadWrite,
        ForeignKeys = true
    };

    return builder.ToString();
}

static Player? GetPlayerById(long id)
{
    using var connection = new SqliteConnection(GetConnectionString());
    connection.Open();

    using var command = connection.CreateCommand();
    command.CommandText = """
        SELECT PlayerID, Username, Email, CreatedDate
        FROM Player
        WHERE PlayerID = @id;
        """;
    command.Parameters.AddWithValue("@id", id);

    using var reader = command.ExecuteReader();
    if (reader.Read())
    {
        return ReadPlayer(reader);
    }

    return null;
}

static long CreatePlayer(Player player)
{
    using var connection = new SqliteConnection(GetConnectionString());
    connection.Open();

    using var command = connection.CreateCommand();
    command.CommandText = """
        INSERT INTO Player (Username, Email, CreatedDate)
        VALUES (@username, @email, @createdDate);
        """;
    command.Parameters.AddWithValue("@username", player.Username);
    command.Parameters.AddWithValue("@email", player.Email);
    command.Parameters.AddWithValue("@createdDate", player.CreatedDate);

    if (command.ExecuteNonQuery() != 1)
    {
        throw new InvalidOperationException("Spilleren blev ikke oprettet.");
    }

    using var getId = connection.CreateCommand();
    getId.CommandText = "SELECT last_insert_rowid();";
    return (long)getId.ExecuteScalar()!;
}

static bool UpdatePlayer(Player player)
{
    using var connection = new SqliteConnection(GetConnectionString());
    connection.Open();

    using var command = connection.CreateCommand();
    command.CommandText = """
        UPDATE Player
        SET Username = @username, Email = @email
        WHERE PlayerID = @id;
        """;
    command.Parameters.AddWithValue("@username", player.Username);
    command.Parameters.AddWithValue("@email", player.Email);
    command.Parameters.AddWithValue("@id", player.PlayerID);

    return command.ExecuteNonQuery() == 1;
}

static bool DeletePlayer(long id)
{
    using var connection = new SqliteConnection(GetConnectionString());
    connection.Open();

    using var command = connection.CreateCommand();
    command.CommandText = "DELETE FROM Player WHERE PlayerID = @id;";
    command.Parameters.AddWithValue("@id", id);

    return command.ExecuteNonQuery() == 1;
}
