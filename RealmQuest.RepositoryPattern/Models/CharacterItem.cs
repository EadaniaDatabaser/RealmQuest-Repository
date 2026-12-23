using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

[PrimaryKey(nameof(CharacterID), nameof(ItemID))]
public class CharacterItem
{
    public long CharacterID { get; set; }
    public long ItemID { get; set; }
    public int Quantity { get; set; }

    [ForeignKey(nameof(ItemID))]
    public ItemType Item { get; set; } = null!;
}
