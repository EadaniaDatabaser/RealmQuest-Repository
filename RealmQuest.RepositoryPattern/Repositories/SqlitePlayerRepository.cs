using Microsoft.Data.Sqlite;

public class SqlitePlayerRepository : IPlayerRepository
{
    private readonly string connectionString;

    public SqlitePlayerRepository(string connectionString)
    {
        this.connectionString = connectionString;
    }

    public List<Player> GetAllPlayers()
    {
        using var connection = new SqliteConnection(connectionString);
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

    public Player? GetPlayerById(long id)
    {
        using var connection = new SqliteConnection(connectionString);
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

    public Player? GetPlayerWithCharacters(long playerId)
    {
        Player? player = GetPlayerById(playerId);
        if (player is null)
        {
            return null;
        }

        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT CharacterID, Name, Level, PlayerID, Gold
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
                Level = reader.GetInt32(2),
                PlayerID = reader.GetInt64(3),
                Gold = reader.GetInt64(4)
            });
        }

        return player;
    }

    public long CreatePlayer(Player player)
    {
        using var connection = new SqliteConnection(connectionString);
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

    public bool UpdatePlayer(Player player)
    {
        using var connection = new SqliteConnection(connectionString);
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

    public bool DeletePlayer(long id)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Player WHERE PlayerID = @id;";
        command.Parameters.AddWithValue("@id", id);

        return command.ExecuteNonQuery() == 1;
    }

    private static Player ReadPlayer(SqliteDataReader reader)
    {
        return new Player
        {
            PlayerID = reader.GetInt64(0),
            Username = reader.GetString(1),
            Email = reader.GetString(2),
            CreatedDate = reader.GetString(3)
        };
    }
}
