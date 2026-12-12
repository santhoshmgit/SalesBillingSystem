using System.ComponentModel.DataAnnotations;

namespace SalesBillingSystem.Models.ViewModels;

public class CreateUserViewModel
{
    [Required, StringLength(160)]
    public string DisplayName { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(12), DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = Roles.SalesClerk;
}
