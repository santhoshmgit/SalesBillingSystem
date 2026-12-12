namespace SalesBillingSystem.Models.ViewModels;

public class DashboardViewModel
{
    public int ActiveCustomers { get; set; }
    public int ActiveProducts { get; set; }
    public int DraftInvoices { get; set; }
    public int IssuedInvoices { get; set; }
    public decimal OutstandingBalance { get; set; }
    public IReadOnlyList<Invoice> RecentInvoices { get; set; } = Array.Empty<Invoice>();
}
