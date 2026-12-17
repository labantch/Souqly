namespace Souqly.Domain.Constants;

public static class AppRoles
{
    public const string Customer = "Customer";
    public const string Seller = "Seller";
    public const string Administrator = "Administrator";
    public const string HubStaff = "HubStaff";
    public const string DeliveryProvider = "DeliveryProvider";

    public static readonly string[] All = [Customer, Seller, Administrator, HubStaff, DeliveryProvider];
}
