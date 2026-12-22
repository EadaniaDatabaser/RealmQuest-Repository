public class Player
{
    public long PlayerID { get; set; }
    public string Username { get; set; } = "";
    public string Email { get; set; } = "";
    public string CreatedDate { get; set; } = "";

    public List<Character> Characters { get; set; } = new List<Character>();
}
