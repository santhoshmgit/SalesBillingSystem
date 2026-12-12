namespace SalesBillingSystem.Models.ViewModels;

public class InvoiceDetailsViewModel
{
    public required Invoice Invoice { get; init; }
    public decimal Paid { get; init; }
    public decimal Outstanding => Invoice.GrandTotal - Paid;
}
