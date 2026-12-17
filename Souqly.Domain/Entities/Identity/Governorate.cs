namespace Souqly.DataAccess.Entities.Identity;

public class Governorate
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;   // English name (used by the Hubs module)
    public string NameAr { get; set; } = null!;
    public bool IsActive { get; set; } = true;
}
