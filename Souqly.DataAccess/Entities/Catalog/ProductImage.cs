
namespace Souqly.DataAccess.Entities.Catalog
{
    public class ProductImage
    {
        public int Id { get; set; }

        public int ProductId { get; set; }

        public string Path { get; set; } = string.Empty;

        public bool IsMain { get; set; }

        public int SortOrder { get; set; }

        public Product Product { get; set; } = null!;
    }
}
