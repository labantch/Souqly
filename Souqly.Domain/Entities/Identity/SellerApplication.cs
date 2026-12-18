using Souqly.Domain.Enums;

namespace Souqly.DataAccess.Entities.Identity;

public class SellerApplication
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public string BusinessName { get; set; } = null!;
    public string Description { get; set; } = null!;
    public string Phone { get; set; } = null!;
    public string NationalId { get; set; } = null!;
    public string Location { get; set; } = null!;
    public string NationalIdFrontPath { get; set; } = null!;
    public string NationalIdBackPath { get; set; } = null!;
    public SellerApplicationStatus Status { get; set; } = SellerApplicationStatus.Pending;
    public string? DecisionReason { get; set; }
    public Guid? ReviewedByAdminId { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
