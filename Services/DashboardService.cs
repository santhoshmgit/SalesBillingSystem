using Microsoft.EntityFrameworkCore;
using SalesBillingSystem.Data;
using SalesBillingSystem.Models;
using SalesBillingSystem.Models.ViewModels;

namespace SalesBillingSystem.Services;

public class DashboardService(ApplicationDbContext db)
{
    public async Task<DashboardViewModel> GetAsync()
    {
        var invoices = db.Invoices.AsNoTracking();
        var issuedInvoices = invoices.Where(invoice => invoice.Status == InvoiceStatus.Issued);
        var balances = await issuedInvoices
            .Select(invoice => new
            {
                invoice.GrandTotal,
                Paid = invoice.Payments.Sum(payment => (decimal?)payment.Amount) ?? 0m
            })
            .ToListAsync();
        var outstanding = balances.Sum(balance => balance.GrandTotal - balance.Paid);

        return new DashboardViewModel
        {
            ActiveCustomers = await db.Customers.CountAsync(customer => customer.IsActive),
            ActiveProducts = await db.Products.CountAsync(product => product.IsActive),
            DraftInvoices = await invoices.CountAsync(invoice => invoice.Status == InvoiceStatus.Draft),
            IssuedInvoices = await invoices.CountAsync(invoice => invoice.Status == InvoiceStatus.Issued),
            OutstandingBalance = outstanding,
            RecentInvoices = await invoices
                .OrderByDescending(invoice => invoice.CreatedAtUtc)
                .Take(8)
                .ToListAsync()
        };
    }
}
