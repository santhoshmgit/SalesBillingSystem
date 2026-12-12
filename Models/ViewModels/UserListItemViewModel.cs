namespace SalesBillingSystem.Models.ViewModels;

public class UserListItemViewModel
{
    public required ApplicationUser User { get; init; }
    public string RoleNames { get; init; } = string.Empty;
    public bool IsLocked { get; init; }
}
