namespace Souqly.DataAccess.Entities.Catalog
{
    public class Category
    {
        public int Id { get; set; }

        public string NameAr { get; set; } = string.Empty;

        public string NameEn { get; set; } = string.Empty;

        public int? ParentId { get; set; }

        public string? ImagePath { get; set; }

        public int SortOrder { get; set; }

        public bool IsActive { get; set; } = true;

        public Category? ParentCategory { get; set; }

        public ICollection<Category> SubCategories { get; set; }
            = new List<Category>();
    }
}
