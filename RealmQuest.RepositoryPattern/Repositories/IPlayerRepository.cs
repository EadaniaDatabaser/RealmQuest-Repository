public interface IPlayerRepository
{
    List<Player> GetAllPlayers();
    Player? GetPlayerById(long id);
    Player? GetPlayerWithCharacters(long playerId);
    long CreatePlayer(Player player);
    bool UpdatePlayer(Player player);
    bool DeletePlayer(long id);
}
