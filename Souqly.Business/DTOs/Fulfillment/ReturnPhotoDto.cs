namespace Souqly.Business.DTOs.Fulfillment;

public class ReturnPhotoDto
{
    public int Id { get; set; }
    public int ReturnRequestId { get; set; }
    public string Url { get; set; } = null!;
    public string? Caption { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UploadReturnPhotoDto
{
    public int ReturnRequestId { get; set; }
    public string? Caption { get; set; }
}
