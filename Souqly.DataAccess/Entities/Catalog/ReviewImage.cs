
namespace Souqly.DataAccess.Entities.Catalog
{
    public class ReviewImage
    {
        public int Id { get; set; }

        public int ReviewId { get; set; }

        public string Path { get; set; } = string.Empty;

        public int SortOrder { get; set; }

        public DateTime CreatedAt { get; set; }

        public Review Review { get; set; } = null!;
    }
}
