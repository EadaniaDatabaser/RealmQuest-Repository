using Microsoft.EntityFrameworkCore;

public class EfPlayerRepository : IPlayerRepository
{
    public List<Player> GetAllPlayers()
    {
        using var context = new RealmQuestContext();
        return context.Player.OrderBy(player => player.PlayerID).ToList();
    }

    public Player? GetPlayerById(long id)
    {
        using var context = new RealmQuestContext();
        return context.Player.Find(id);
    }

    public Player? GetPlayerWithCharacters(long playerId)
    {
        using var context = new RealmQuestContext();
        return context.Player
            .Include(player => player.Characters.OrderBy(character => character.CharacterID))
            .FirstOrDefault(player => player.PlayerID == playerId);
    }

    public long CreatePlayer(Player player)
    {
        using var context = new RealmQuestContext();
        var newPlayer = new Player
        {
            Username = player.Username,
            Email = player.Email,
            CreatedDate = player.CreatedDate
        };

        context.Player.Add(newPlayer);
        context.SaveChanges();
        return newPlayer.PlayerID;
    }

    public bool UpdatePlayer(Player player)
    {
        using var context = new RealmQuestContext();
        Player? savedPlayer = context.Player.Find(player.PlayerID);
        if (savedPlayer is null)
        {
            return false;
        }

        savedPlayer.Username = player.Username;
        savedPlayer.Email = player.Email;
        context.SaveChanges();
        return true;
    }

    public bool DeletePlayer(long id)
    {
        using var context = new RealmQuestContext();
        Player? player = context.Player.Find(id);
        if (player is null)
        {
            return false;
        }

        context.Player.Remove(player);
        context.SaveChanges();
        return true;
    }
}
