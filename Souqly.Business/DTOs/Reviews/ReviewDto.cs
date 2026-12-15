using Microsoft.AspNetCore.Http;

namespace Souqly.Business.DTOs.Reviews;

public class ReviewDto
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public Guid UserId { get; set; }

    public int SellerOrderId { get; set; }

    public byte Rating { get; set; }

    public string? Comment { get; set; }

    public bool IsHidden { get; set; }

    public DateTime CreatedAt { get; set; }

    public List<string> ImagePaths { get; set; } = new();
}

public class CreateReviewDto
{
    public int ProductId { get; set; }

    public Guid UserId { get; set; }

    public int SellerOrderId { get; set; }

    public byte Rating { get; set; }

    public string? Comment { get; set; }

    public List<IFormFile>? Images { get; set; }
}