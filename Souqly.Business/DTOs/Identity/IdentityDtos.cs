using Souqly.Domain.Enums;

namespace Souqly.Business.DTOs.Identity;

public sealed record GovernorateDto(int Id, string NameEn, string NameAr);

public sealed record AddressDto
{
    public int Id { get; init; }
    public int GovernorateId { get; init; }
    public string GovernorateNameEn { get; init; } = "";
    public string GovernorateNameAr { get; init; } = "";
    public string City { get; init; } = "";
    public string Street { get; init; } = "";
    public string Building { get; init; } = "";
    public string? Notes { get; init; }
    public string? Phone { get; init; }
    public bool IsDefault { get; init; }
}

public sealed record SellerApplicationDto(
    int Id, Guid UserId, string ApplicantName, string Email, string BusinessName, string Description,
    string Phone, string NationalId, string Location, string NationalIdFrontPath, string NationalIdBackPath,
    SellerApplicationStatus Status, string? DecisionReason, DateTime CreatedAt);

public sealed record UserSummaryDto(Guid Id, string FullName, string Email, string? Phone, bool IsSuspended, IReadOnlyList<string> Roles);

public sealed record UserPageDto(IReadOnlyList<UserSummaryDto> Users, int Page, int TotalPages);

public sealed record CreateStaffDto(string Role, string FullName, string Email, string? Phone, string Password, int? HubId);

public sealed record HubOptionDto(int Id, string Name);

public sealed record SellerCoverageDto(int StorefrontId, IReadOnlyList<int> GovernorateIds);
