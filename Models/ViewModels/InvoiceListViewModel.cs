using Microsoft.AspNetCore.Mvc.Rendering;

namespace SalesBillingSystem.Models.ViewModels;

public class InvoiceListViewModel
{
    public string? Search { get; set; }
    public string? Status { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public IEnumerable<SelectListItem> Statuses { get; set; } = Array.Empty<SelectListItem>();
    public IReadOnlyList<Invoice> Invoices { get; set; } = Array.Empty<Invoice>();
}
