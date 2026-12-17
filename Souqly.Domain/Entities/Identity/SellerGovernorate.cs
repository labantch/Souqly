using Souqly.Domain.Entities.Catalog;

namespace Souqly.DataAccess.Entities.Identity;

// Delivery coverage of a seller, keyed by storefront (see ERD).
public class SellerGovernorate
{
    public int StorefrontId { get; set; }
    public int GovernorateId { get; set; }
    public Storefront Storefront { get; set; } = null!;
    public Governorate Governorate { get; set; } = null!;
}
