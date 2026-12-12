using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SalesBillingSystem.Data;
using SalesBillingSystem.Models;
using SalesBillingSystem.Models.ViewModels;

namespace SalesBillingSystem.Controllers;

[Authorize(Roles = Roles.Staff)]
public class CustomersController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? search, bool includeInactive = false)
    {
        var query = db.Customers.AsNoTracking();
        if (!includeInactive)
        {
            query = query.Where(customer => customer.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(customer =>
                customer.Name.Contains(search) ||
                (customer.Email != null && customer.Email.Contains(search)) ||
                (customer.Phone != null && customer.Phone.Contains(search)));
        }

        ViewData["Search"] = search;
        ViewData["IncludeInactive"] = includeInactive;
        return View(await query.OrderBy(customer => customer.Name).ToListAsync());
    }

    [HttpGet]
    public IActionResult Create() => View("Form", new CustomerFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(CustomerFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        db.Customers.Add(new Customer
        {
            Name = model.Name.Trim(),
            Email = NormalizeOptional(model.Email),
            Phone = NormalizeOptional(model.Phone),
            BillingAddress = NormalizeOptional(model.BillingAddress),
            Gstin = NormalizeOptional(model.Gstin)?.ToUpperInvariant()
        });
        await db.SaveChangesAsync();
        TempData["Success"] = "Customer created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var customer = await db.Customers.FindAsync(id);
        if (customer is null)
        {
            return NotFound();
        }

        return View("Form", new CustomerFormViewModel
        {
            CustomerId = customer.CustomerId,
            Name = customer.Name,
            Email = customer.Email,
            Phone = customer.Phone,
            BillingAddress = customer.BillingAddress,
            Gstin = customer.Gstin
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, CustomerFormViewModel model)
    {
        if (id != model.CustomerId)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        var customer = await db.Customers.FindAsync(id);
        if (customer is null)
        {
            return NotFound();
        }

        customer.Name = model.Name.Trim();
        customer.Email = NormalizeOptional(model.Email);
        customer.Phone = NormalizeOptional(model.Phone);
        customer.BillingAddress = NormalizeOptional(model.BillingAddress);
        customer.Gstin = NormalizeOptional(model.Gstin)?.ToUpperInvariant();
        await db.SaveChangesAsync();
        TempData["Success"] = "Customer updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var customer = await db.Customers.FindAsync(id);
        if (customer is null)
        {
            return NotFound();
        }

        customer.IsActive = !customer.IsActive;
        await db.SaveChangesAsync();
        TempData["Success"] = customer.IsActive ? "Customer activated." : "Customer deactivated.";
        return RedirectToAction(nameof(Index), new { includeInactive = true });
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
