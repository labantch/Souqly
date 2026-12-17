namespace Souqly.DataAccess.Entities.Identity;

public class DeliveryProvider
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; } = null!;
    public string? Phone { get; set; }
    public bool IsActive { get; set; } = true;
}
