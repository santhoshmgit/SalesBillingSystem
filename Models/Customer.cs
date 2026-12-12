using System.ComponentModel.DataAnnotations;

namespace SalesBillingSystem.Models;

public class Customer
{
    public int CustomerId { get; set; }

    [Required, StringLength(160)]
    public string Name { get; set; } = string.Empty;

    [EmailAddress, StringLength(254)]
    public string? Email { get; set; }

    [Phone, StringLength(30)]
    public string? Phone { get; set; }

    [StringLength(500)]
    public string? BillingAddress { get; set; }

    [StringLength(15)]
    public string? Gstin { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
}
