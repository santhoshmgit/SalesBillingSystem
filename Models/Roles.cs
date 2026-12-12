namespace SalesBillingSystem.Models;

public static class Roles
{
    public const string Administrator = "Administrator";
    public const string SalesClerk = "SalesClerk";
    public const string Staff = Administrator + "," + SalesClerk;
}
