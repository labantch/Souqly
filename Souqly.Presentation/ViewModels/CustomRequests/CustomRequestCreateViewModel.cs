using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Souqly.Presentation.ViewModels.CustomRequests;

public class CustomRequestCreateViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "A seller storefront must be selected.")]
    public int StorefrontId { get; set; }

    public int? ProductId { get; set; }
    public string? StoreName { get; set; }
    public string? ProductTitle { get; set; }

    [Required(ErrorMessage = "Please describe the custom item you want.")]
    [StringLength(2000, ErrorMessage = "Description cannot exceed 2000 characters.")]
    public string Description { get; set; } = string.Empty;

    [Range(1, 99, ErrorMessage = "Quantity must be between 1 and 99.")]
    public int Quantity { get; set; } = 1;

    public DateTime? WantedByDate { get; set; }

    public List<IFormFile>? ReferenceImages { get; set; }
    public IFormFileCollection? Images { get; set; }
}
