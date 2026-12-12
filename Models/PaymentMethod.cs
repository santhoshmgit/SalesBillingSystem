using System.ComponentModel.DataAnnotations;

namespace SalesBillingSystem.Models;

public enum PaymentMethod
{
    Cash,

    [Display(Name = "UPI")]
    Upi,

    Card,

    [Display(Name = "Bank Transfer")]
    BankTransfer
}
