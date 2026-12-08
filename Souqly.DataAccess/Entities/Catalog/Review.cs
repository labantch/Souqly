
namespace Souqly.DataAccess.Entities.Catalog
{
    public class Review
    {
        public int Id { get; set; }

        public int ProductId { get; set; }

        public Guid UserId { get; set; }

        public int SellerOrderId { get; set; }

        public byte Rating { get; set; }

        public string? Comment { get; set; }

        public bool IsHidden { get; set; }

        public DateTime CreatedAt { get; set; }

        public Product Product { get; set; } = null!;

        public ICollection<ReviewImage> ReviewImages { get; set; }
            = new List<ReviewImage>();
    }
}

