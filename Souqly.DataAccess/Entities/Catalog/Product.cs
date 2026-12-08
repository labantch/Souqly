
using Souqly.DataAccess.Enums;

namespace Souqly.DataAccess.Entities.Catalog
{
    public class Product
    {
        public int Id { get; set; }

        public int StorefrontId { get; set; }

        public int CategoryId { get; set; }

        public string? NameAr { get; set; }

        public string? NameEn { get; set; }

        public string? DescriptionAr { get; set; }

        public string? DescriptionEn { get; set; }

        public decimal Price { get; set; }

        public int Stock { get; set; }

        public ProductStatus Status { get; set; }

        public FulfillmentType FulfillmentType { get; set; }

        public int PrepDays { get; set; }

        public bool AcceptsCustomRequests { get; set; }

        public string? RejectReason { get; set; }

        public Guid? ReviewedByAdminId { get; set; }

        public DateTime? ReviewedAt { get; set; }

        public bool IsHidden { get; set; }

        public DateTime CreatedAt { get; set; }

        public bool IsDeleted { get; set; }

        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        public Storefront Storefront { get; set; } = null!;

        public Category Category { get; set; } = null!;

        public ICollection<ProductImage> ProductImages { get; set; }
            = new List<ProductImage>();

        public ICollection<ProductAttribute> ProductAttributes { get; set; }
            = new List<ProductAttribute>();

        public ICollection<Review> Reviews { get; set; }
            = new List<Review>();
    }
}

