using System.ComponentModel.DataAnnotations;

namespace SalesBillingSystem.Models;

public class Invoice
{
    public int InvoiceId { get; set; }

    [StringLength(30)]
    public string? InvoiceNumber { get; set; }

    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }

    [Required]
    public string CreatedByUserId { get; set; } = string.Empty;
    public ApplicationUser? CreatedByUser { get; set; }

    [Required, StringLength(160)]
    public string CustomerNameSnapshot { get; set; } = string.Empty;

    [StringLength(500)]
    public string? BillingAddressSnapshot { get; set; }

    [StringLength(15)]
    public string? CustomerGstinSnapshot { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? IssuedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }

    [StringLength(300)]
    public string? CancellationReason { get; set; }

    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;
    public decimal Subtotal { get; set; }
    public decimal GstTotal { get; set; }
    public decimal GrandTotal { get; set; }

    public ICollection<InvoiceItem> Items { get; set; } = new List<InvoiceItem>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
