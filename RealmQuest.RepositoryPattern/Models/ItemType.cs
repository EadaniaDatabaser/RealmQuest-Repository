using System.ComponentModel.DataAnnotations;

public class ItemType
{
    [Key]
    public long ItemID { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Rarity { get; set; } = "";
    public int SellPrice { get; set; }
}
