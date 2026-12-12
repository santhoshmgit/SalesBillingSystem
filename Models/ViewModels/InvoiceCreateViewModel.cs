using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace SalesBillingSystem.Models.ViewModels;

public class InvoiceCreateViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Choose a customer.")]
    public int CustomerId { get; set; }

    public List<InvoiceLineInputViewModel> Items { get; set; } = new();
    public IEnumerable<SelectListItem> Customers { get; set; } = Array.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> Products { get; set; } = Array.Empty<SelectListItem>();
}

public class InvoiceLineInputViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Choose a product.")]
    public int ProductId { get; set; }

    [Range(1, 100000, ErrorMessage = "Quantity must be at least one.")]
    public int Quantity { get; set; } = 1;
}
