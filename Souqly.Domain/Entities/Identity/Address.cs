using Souqly.DataAccess.Entities.Identity;

namespace Souqly.Domain.Entities.Identity;

public class Address
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public int GovernorateId { get; set; }
    public string City { get; set; } = null!;
    public string Street { get; set; } = null!;
    public string Building { get; set; } = null!;
    public string? Notes { get; set; }
    public string? Phone { get; set; }
    public bool IsDefault { get; set; }
    public Governorate Governorate { get; set; } = null!;
}
