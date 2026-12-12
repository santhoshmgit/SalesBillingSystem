using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SalesBillingSystem.Data;
using SalesBillingSystem.Models;
using SalesBillingSystem.Models.ViewModels;
using SalesBillingSystem.Services;

namespace SalesBillingSystem.Controllers;

[Authorize(Roles = Roles.Staff)]
public class PaymentsController(
    ApplicationDbContext db,
    PaymentService paymentService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Create(int invoiceId)
    {
        var invoice = await db.Invoices
            .Include(item => item.Payments)
            .FirstOrDefaultAsync(item => item.InvoiceId == invoiceId);
        if (invoice is null)
        {
            return NotFound();
        }

        if (invoice.Status != InvoiceStatus.Issued)
        {
            return BadRequest("Payments can only be recorded for issued invoices.");
        }

        var outstanding = invoice.GrandTotal - invoice.Payments.Sum(payment => payment.Amount);
        if (outstanding <= 0)
        {
            return BadRequest("This invoice is already fully paid.");
        }

        ViewData["InvoiceNumber"] = invoice.InvoiceNumber;
        ViewData["Outstanding"] = outstanding;
        return View(new PaymentFormViewModel { InvoiceId = invoiceId, Amount = outstanding });
    }

    [HttpPost]
    public async Task<IActionResult> Create(PaymentFormViewModel model)
    {
        var invoice = await db.Invoices
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.InvoiceId == model.InvoiceId);
        if (invoice is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            await PopulatePaymentDetailsAsync(model.InvoiceId);
            return View(model);
        }

        try
        {
            var balance = await paymentService.RecordPaymentAsync(
                model.InvoiceId,
                model.Amount,
                model.Method,
                model.Reference);
            TempData["Success"] = balance == 0m
                ? "Full payment recorded."
                : $"Payment recorded. Outstanding balance: {balance:N2}.";
            return RedirectToAction("Details", "Invoices", new { id = model.InvoiceId });
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            await PopulatePaymentDetailsAsync(model.InvoiceId);
            return View(model);
        }
    }

    private async Task PopulatePaymentDetailsAsync(int invoiceId)
    {
        var invoice = await db.Invoices
            .AsNoTracking()
            .Include(item => item.Payments)
            .FirstOrDefaultAsync(item => item.InvoiceId == invoiceId);
        ViewData["InvoiceNumber"] = invoice?.InvoiceNumber;
        ViewData["Outstanding"] = invoice is null
            ? 0m
            : invoice.GrandTotal - invoice.Payments.Sum(payment => payment.Amount);
    }
}
