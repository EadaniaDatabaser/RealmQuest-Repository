using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

public class RealmQuestContext : DbContext
{
    public DbSet<Player> Player => Set<Player>();
    public DbSet<Character> Character => Set<Character>();
    public DbSet<CharacterItem> CharacterItem => Set<CharacterItem>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "RealmQuest.db");
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadWrite,
            ForeignKeys = true
        };

        options.UseSqlite(builder.ToString());
    }
}
