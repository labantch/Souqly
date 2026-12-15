using System;
using System.Collections.Generic;
using System.Text;


namespace Souqly.Business.DTOs.Categories;

public class UpdateCategoryDto
{
    public int Id { get; set; }

    public string NameAr { get; set; } = string.Empty;

    public string NameEn { get; set; } = string.Empty;

    public int? ParentId { get; set; }

    public string? ImagePath { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; }
}
