namespace Souqly.DataAccess.Entities.Orders;

public class IdempotencyKey
{
    public Guid Key { get; set; }
    public int ParentOrderId { get; set; }
    public DateTime CreatedAt { get; set; }

    public ParentOrder ParentOrder { get; set; } = null!;

}