using System.ComponentModel.DataAnnotations;

namespace SalesBillingSystem.Models;

public class Product
{
    public int ProductId { get; set; }

    [Required, StringLength(40)]
    public string Sku { get; set; } = string.Empty;

    [Required, StringLength(160)]
    public string Name { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "9999999999999999.99")]
    public decimal UnitPrice { get; set; }

    [Range(typeof(decimal), "0", "100")]
    public decimal GstRate { get; set; }

    [Range(0, int.MaxValue)]
    public int StockQuantity { get; set; }

    public int StockVersion { get; set; }

    public bool IsActive { get; set; } = true;
}
