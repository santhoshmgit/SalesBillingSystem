using System.ComponentModel.DataAnnotations;

namespace SalesBillingSystem.Models;

public class InvoiceItem
{
    public int InvoiceItemId { get; set; }
    public int InvoiceId { get; set; }
    public Invoice? Invoice { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }

    [Required, StringLength(160)]
    public string ProductNameSnapshot { get; set; } = string.Empty;

    [Required, StringLength(40)]
    public string SkuSnapshot { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }
    public decimal GstRate { get; set; }
    public decimal Subtotal { get; set; }
    public decimal GstAmount { get; set; }
    public decimal LineTotal { get; set; }
}
