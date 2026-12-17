namespace Souqly.Business.DTOs.Orders;

public class OrderStatusHistoryDto
{
    public int Id { get; set; }
    public int SellerOrderId { get; set; }
    public string FromStatus { get; set; } = null!;
    public string ToStatus { get; set; } = null!;
    public Guid? ChangedByUserId { get; set; }
    public string? Reason { get; set; }
    public DateTime At { get; set; }
}
