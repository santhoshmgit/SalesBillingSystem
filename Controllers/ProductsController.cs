using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SalesBillingSystem.Data;
using SalesBillingSystem.Models;
using SalesBillingSystem.Models.ViewModels;

namespace SalesBillingSystem.Controllers;

[Authorize(Roles = Roles.Staff)]
public class ProductsController(ApplicationDbContext db) : Controller
{
    private static readonly decimal[] AllowedGstRates = [5m, 12m, 18m, 28m];

    public async Task<IActionResult> Index(string? search, bool includeInactive = false)
    {
        var query = db.Products.AsNoTracking();
        if (!includeInactive)
        {
            query = query.Where(product => product.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(product =>
                product.Name.Contains(search) || product.Sku.Contains(search));
        }

        ViewData["Search"] = search;
        ViewData["IncludeInactive"] = includeInactive;
        return View(await query.OrderBy(product => product.Name).ToListAsync());
    }

    [HttpGet, Authorize(Roles = Roles.Administrator)]
    public IActionResult Create() => View("Form", new ProductFormViewModel());

    [HttpPost, Authorize(Roles = Roles.Administrator)]
    public async Task<IActionResult> Create(ProductFormViewModel model)
    {
        ValidateGstRate(model.GstRate);
        ValidateUnitPrice(model.UnitPrice);
        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        var sku = model.Sku.Trim().ToUpperInvariant();
        if (await db.Products.AnyAsync(product => product.Sku == sku))
        {
            ModelState.AddModelError(nameof(model.Sku), "That SKU is already in use.");
            return View("Form", model);
        }

        db.Products.Add(new Product
        {
            Sku = sku,
            Name = model.Name.Trim(),
            UnitPrice = model.UnitPrice,
            GstRate = model.GstRate,
            StockQuantity = model.StockQuantity
        });
        await db.SaveChangesAsync();

        TempData["Success"] = "Product created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet, Authorize(Roles = Roles.Administrator)]
    public async Task<IActionResult> Edit(int id)
    {
        var product = await db.Products.FindAsync(id);
        if (product is null)
        {
            return NotFound();
        }

        return View("Form", new ProductFormViewModel
        {
            ProductId = product.ProductId,
            Sku = product.Sku,
            Name = product.Name,
            UnitPrice = product.UnitPrice,
            GstRate = product.GstRate,
            StockQuantity = product.StockQuantity
        });
    }

    [HttpPost, Authorize(Roles = Roles.Administrator)]
    public async Task<IActionResult> Edit(int id, ProductFormViewModel model)
    {
        if (id != model.ProductId)
        {
            return BadRequest();
        }

        ValidateGstRate(model.GstRate);
        ValidateUnitPrice(model.UnitPrice);
        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        var product = await db.Products.FindAsync(id);
        if (product is null)
        {
            return NotFound();
        }

        var sku = model.Sku.Trim().ToUpperInvariant();
        if (await db.Products.AnyAsync(existing =>
                existing.ProductId != id && existing.Sku == sku))
        {
            ModelState.AddModelError(nameof(model.Sku), "That SKU is already in use.");
            return View("Form", model);
        }

        product.Sku = sku;
        product.Name = model.Name.Trim();
        product.UnitPrice = model.UnitPrice;
        product.GstRate = model.GstRate;
        product.StockQuantity = model.StockQuantity;
        product.StockVersion++;

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            ModelState.AddModelError(string.Empty, "Stock or product details changed while you were editing. Reload and try again.");
            return View("Form", model);
        }

        TempData["Success"] = "Product updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, Authorize(Roles = Roles.Administrator)]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var product = await db.Products.FindAsync(id);
        if (product is null)
        {
            return NotFound();
        }

        product.IsActive = !product.IsActive;
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "Product stock or details changed. Reload the product before changing its status.";
            return RedirectToAction(nameof(Index), new { includeInactive = true });
        }

        TempData["Success"] = product.IsActive ? "Product activated." : "Product deactivated.";
        return RedirectToAction(nameof(Index), new { includeInactive = true });
    }

    private void ValidateGstRate(decimal rate)
    {
        if (!AllowedGstRates.Contains(rate))
        {
            ModelState.AddModelError(nameof(ProductFormViewModel.GstRate),
                "Choose a GST rate of 5%, 12%, 18%, or 28%.");
        }
    }

    private void ValidateUnitPrice(decimal price)
    {
        if (price != decimal.Round(price, 2))
        {
            ModelState.AddModelError(nameof(ProductFormViewModel.UnitPrice),
                "Enter a price with no more than two decimal places.");
        }
    }
}
