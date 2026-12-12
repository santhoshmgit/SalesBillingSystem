using System.ComponentModel.DataAnnotations;

namespace SalesBillingSystem.Models.ViewModels;

public class PaymentFormViewModel
{
    public int InvoiceId { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999999999.99")]
    public decimal Amount { get; set; }

    [EnumDataType(typeof(PaymentMethod))]
    public PaymentMethod Method { get; set; }

    [StringLength(100)]
    public string? Reference { get; set; }
}
