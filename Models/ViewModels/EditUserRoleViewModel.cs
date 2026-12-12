using System.ComponentModel.DataAnnotations;

namespace SalesBillingSystem.Models.ViewModels;

public class EditUserRoleViewModel
{
    [Required]
    public string UserId { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = Roles.SalesClerk;
}
