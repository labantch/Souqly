using Souqly.DataAccess.Entities.Identity;

namespace Souqly.Domain.Entities.Identity;

public class Address
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
<<<<<<< Updated upstream
    public int GovernorateId { get; set; }
    public string City { get; set; } = null!;
    public string Street { get; set; } = null!;
    public string Building { get; set; } = null!;
    public string? Notes { get; set; }
    public string? Phone { get; set; }
    public bool IsDefault { get; set; }
    public Governorate Governorate { get; set; } = null!;
}
=======
    public string? FullName { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Governorate { get; set; }
    public string? City { get; set; }
    public string? Street { get; set; }
    public string? BuildingNumber { get; set; }
    public string? Floor { get; set; }
    public string? ApartmentNumber { get; set; }
    public string? Landmark { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public bool IsDefault { get; set; }
    public string? Label { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
>>>>>>> Stashed changes
