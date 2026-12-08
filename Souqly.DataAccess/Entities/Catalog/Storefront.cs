
namespace Souqly.DataAccess.Entities.Catalog;

public class Storefront
{
    public int Id { get; set; }

    public Guid SellerUserId { get; set; }

    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;

    public string? DescriptionAr { get; set; }
    public string? DescriptionEn { get; set; }

    public string? LogoPath { get; set; }
    public string? BannerPath { get; set; }

    public string Status { get; set; } = string.Empty;

    public Guid? ReviewedByAdminId { get; set; }
    public DateTime? ReviewedAt { get; set; }

    public bool AcceptsCustomRequests { get; set; }

    public DateTime CreatedAt { get; set; }
    public bool IsDeleted { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<Product> Products { get; set; } = new List<Product>();
}
