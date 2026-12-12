using System.ComponentModel.DataAnnotations;

namespace SalesBillingSystem.Models;

public class Payment
{
    public int PaymentId { get; set; }
    public int InvoiceId { get; set; }
    public Invoice? Invoice { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public DateTime PaidAtUtc { get; set; } = DateTime.UtcNow;

    [StringLength(100)]
    public string? Reference { get; set; }
}
