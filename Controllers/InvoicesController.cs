using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SalesBillingSystem.Data;
using SalesBillingSystem.Models;
using SalesBillingSystem.Models.ViewModels;
using SalesBillingSystem.Services;

namespace SalesBillingSystem.Controllers;

[Authorize(Roles = Roles.Staff)]
public class InvoicesController(
    ApplicationDbContext db,
    InvoiceService invoiceService) : Controller
{
    public async Task<IActionResult> Index(
        string? search,
        string? status,
        DateTime? fromDate,
        DateTime? toDate)
    {
        var query = db.Invoices.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(invoice =>
                (invoice.InvoiceNumber != null && invoice.InvoiceNumber.Contains(search)) ||
                invoice.CustomerNameSnapshot.Contains(search));
        }

        if (Enum.TryParse<InvoiceStatus>(status, true, out var parsedStatus))
        {
            query = query.Where(invoice => invoice.Status == parsedStatus);
        }

        if (fromDate.HasValue)
        {
            var fromUtc = DateTime.SpecifyKind(fromDate.Value.Date, DateTimeKind.Local).ToUniversalTime();
            query = query.Where(invoice => invoice.CreatedAtUtc >= fromUtc);
        }

        if (toDate.HasValue)
        {
            var until = DateTime.SpecifyKind(toDate.Value.Date.AddDays(1), DateTimeKind.Local).ToUniversalTime();
            query = query.Where(invoice => invoice.CreatedAtUtc < until);
        }

        var model = new InvoiceListViewModel
        {
            Search = search,
            Status = status,
            FromDate = fromDate,
            ToDate = toDate,
            Statuses = new[]
            {
                new SelectListItem("All statuses", string.Empty),
                new SelectListItem("Draft", nameof(InvoiceStatus.Draft)),
                new SelectListItem("Issued", nameof(InvoiceStatus.Issued)),
                new SelectListItem("Cancelled", nameof(InvoiceStatus.Cancelled))
            },
            Invoices = await query.OrderByDescending(invoice => invoice.CreatedAtUtc).ToListAsync()
        };
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new InvoiceCreateViewModel
        {
            Items = [new InvoiceLineInputViewModel()]
        };
        await PopulateListsAsync(model);
        return View("Form", model);
    }

    [HttpPost]
    public async Task<IActionResult> Create(InvoiceCreateViewModel model)
    {
        if (model.Items.Count == 0)
        {
            ModelState.AddModelError(nameof(model.Items), "Add at least one product.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateListsAsync(model);
            return View("Form", model);
        }

        try
        {
            var invoice = await invoiceService.CreateDraftAsync(model, User.GetUserId());
            TempData["Success"] = "Draft invoice created.";
            return RedirectToAction(nameof(Details), new { id = invoice.InvoiceId });
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            await PopulateListsAsync(model);
            return View("Form", model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var invoice = await db.Invoices
            .Include(item => item.Items)
            .FirstOrDefaultAsync(item => item.InvoiceId == id);
        if (invoice is null)
        {
            return NotFound();
        }

        if (invoice.Status != InvoiceStatus.Draft)
        {
            return BadRequest("Only draft invoices can be edited.");
        }

        var model = new InvoiceCreateViewModel
        {
            CustomerId = invoice.CustomerId,
            Items = invoice.Items.Select(item => new InvoiceLineInputViewModel
            {
                ProductId = item.ProductId,
                Quantity = item.Quantity
            }).ToList()
        };
        await PopulateListsAsync(model);
        ViewData["InvoiceNumber"] = invoice.InvoiceNumber;
        return View("Form", model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, InvoiceCreateViewModel model)
    {
        if (model.Items.Count == 0)
        {
            ModelState.AddModelError(nameof(model.Items), "Add at least one product.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateListsAsync(model);
            ViewData["InvoiceNumber"] = await db.Invoices
                .Where(invoice => invoice.InvoiceId == id)
                .Select(invoice => invoice.InvoiceNumber)
                .FirstOrDefaultAsync();
            return View("Form", model);
        }

        try
        {
            await invoiceService.UpdateDraftAsync(id, model);
            TempData["Success"] = "Draft invoice updated.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            await PopulateListsAsync(model);
            ViewData["InvoiceNumber"] = await db.Invoices
                .Where(invoice => invoice.InvoiceId == id)
                .Select(invoice => invoice.InvoiceNumber)
                .FirstOrDefaultAsync();
            return View("Form", model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var invoice = await db.Invoices
            .AsNoTracking()
            .Include(item => item.Items)
            .Include(item => item.Payments)
            .FirstOrDefaultAsync(item => item.InvoiceId == id);
        if (invoice is null)
        {
            return NotFound();
        }

        return View(new InvoiceDetailsViewModel
        {
            Invoice = invoice,
            Paid = invoice.Payments.Sum(payment => payment.Amount)
        });
    }

    [HttpPost]
    public async Task<IActionResult> Issue(int id)
    {
        try
        {
            await invoiceService.IssueAsync(id);
            TempData["Success"] = "Invoice issued and stock updated.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["Error"] = exception.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id, string reason)
    {
        try
        {
            await invoiceService.CancelAsync(id, reason);
            TempData["Success"] = "Invoice cancelled.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["Error"] = exception.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task PopulateListsAsync(InvoiceCreateViewModel model)
    {
        model.Customers = await db.Customers
            .AsNoTracking()
            .Where(customer => customer.IsActive)
            .OrderBy(customer => customer.Name)
            .Select(customer => new SelectListItem(customer.Name, customer.CustomerId.ToString(CultureInfo.InvariantCulture)))
            .ToListAsync();
        model.Products = await db.Products
            .AsNoTracking()
            .Where(product => product.IsActive)
            .OrderBy(product => product.Name)
            .Select(product => new SelectListItem(
                $"{product.Name} ({product.Sku}) - {product.UnitPrice:N2}, stock {product.StockQuantity}",
                product.ProductId.ToString(CultureInfo.InvariantCulture)))
            .ToListAsync();
    }
}

internal static class ClaimsPrincipalExtensions
{
    public static string GetUserId(this System.Security.Claims.ClaimsPrincipal principal) =>
        principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
        ?? throw new InvalidOperationException("The signed-in user identifier is unavailable.");
}
