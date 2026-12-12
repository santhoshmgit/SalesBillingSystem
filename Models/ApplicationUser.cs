using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace SalesBillingSystem.Models;

public class ApplicationUser : IdentityUser
{
    [Required, StringLength(160)]
    public string DisplayName { get; set; } = string.Empty;
}
