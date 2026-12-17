using Souqly.Domain.Entities.Fulfillment;

namespace Souqly.Domain.Entities.Identity;

public class DeliveryProvider
{
    public int Id { get; set; }
<<<<<<< Updated upstream
    public Guid UserId { get; set; }
    public string Name { get; set; } = null!;
    public string? Phone { get; set; }
    public bool IsActive { get; set; } = true;
}
=======
    public string Name { get; set; } = null!;
    public string? Code { get; set; }
    public string? Description { get; set; }
    public string? ApiEndpoint { get; set; }
    public string? ApiKey { get; set; }
    public bool IsActive { get; set; }
    public bool SupportsTracking { get; set; }
    public bool SupportsPickup { get; set; }
    public bool SupportsReturn { get; set; }
    public int DisplayOrder { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public ICollection<Shipment> Shipments { get; set; } = new List<Shipment>();
}
>>>>>>> Stashed changes
