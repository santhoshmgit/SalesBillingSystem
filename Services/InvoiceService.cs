using System.Data;
using Microsoft.EntityFrameworkCore;
using SalesBillingSystem.Data;
using SalesBillingSystem.Models;
using SalesBillingSystem.Models.ViewModels;

namespace SalesBillingSystem.Services;

public class InvoiceService(ApplicationDbContext db)
{
    private static readonly decimal[] AllowedGstRates = [5m, 12m, 18m, 28m];
    private const decimal MaximumMoney = 9999999999999999.99m;

    public async Task<Invoice> CreateDraftAsync(InvoiceCreateViewModel input, string userId)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var invoice = await BuildInvoiceAsync(input, userId);
        db.Invoices.Add(invoice);
        await db.SaveChangesAsync();
        invoice.InvoiceNumber = $"INV-{invoice.InvoiceId:D6}";
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return invoice;
    }

    public async Task UpdateDraftAsync(int invoiceId, InvoiceCreateViewModel input)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var invoice = await LockInvoiceAsync(invoiceId);

        if (invoice is null || invoice.Status != InvoiceStatus.Draft)
        {
            throw new InvalidOperationException("Only an existing draft invoice can be edited.");
        }

        await db.Entry(invoice).Collection(existing => existing.Items).LoadAsync();
        var replacement = await BuildInvoiceAsync(input, invoice.CreatedByUserId);
        db.InvoiceItems.RemoveRange(invoice.Items);
        invoice.CustomerId = replacement.CustomerId;
        invoice.CustomerNameSnapshot = replacement.CustomerNameSnapshot;
        invoice.BillingAddressSnapshot = replacement.BillingAddressSnapshot;
        invoice.CustomerGstinSnapshot = replacement.CustomerGstinSnapshot;
        invoice.Subtotal = replacement.Subtotal;
        invoice.GstTotal = replacement.GstTotal;
        invoice.GrandTotal = replacement.GrandTotal;
        invoice.Items.Clear();
        foreach (var item in replacement.Items)
        {
            invoice.Items.Add(item);
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task IssueAsync(int invoiceId)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        var invoice = await LockInvoiceAsync(invoiceId);
        if (invoice is null || invoice.Status != InvoiceStatus.Draft)
        {
            throw new InvalidOperationException("Only a draft invoice can be issued.");
        }

        if (!await db.Customers.AnyAsync(customer =>
                customer.CustomerId == invoice.CustomerId && customer.IsActive))
        {
            throw new InvalidOperationException("The invoice customer is inactive. Reactivate the customer before issuing.");
        }

        await db.Entry(invoice).Collection(existing => existing.Items).LoadAsync();
        if (invoice.Items.Count == 0)
        {
            throw new InvalidOperationException("An invoice must contain at least one product.");
        }

        foreach (var group in invoice.Items.GroupBy(item => item.ProductId))
        {
            var quantity = group.Sum(item => item.Quantity);
            var affected = await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE Products SET StockQuantity = StockQuantity - {quantity}, StockVersion = StockVersion + 1 WHERE ProductId = {group.Key} AND IsActive = 1 AND StockQuantity >= {quantity}");

            if (affected != 1)
            {
                throw new InvalidOperationException(
                    $"There is not enough active stock for {group.First().ProductNameSnapshot}. The invoice was not issued.");
            }
        }

        invoice.Status = InvoiceStatus.Issued;
        invoice.IssuedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task CancelAsync(int invoiceId, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new InvalidOperationException("Provide a reason for cancelling the invoice.");
        }
        if (reason.Trim().Length > 300)
        {
            throw new InvalidOperationException("The cancellation reason must be 300 characters or fewer.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        var invoice = await LockInvoiceAsync(invoiceId);
        if (invoice is null || invoice.Status == InvoiceStatus.Cancelled)
        {
            throw new InvalidOperationException("The invoice does not exist or is already cancelled.");
        }

        if (invoice.Status == InvoiceStatus.Issued)
        {
            var hasPayments = await db.Payments.AnyAsync(payment => payment.InvoiceId == invoiceId);
            if (hasPayments)
            {
                throw new InvalidOperationException(
                    "This invoice has a payment and cannot be cancelled. Resolve the payment outside the system first.");
            }

            await db.Entry(invoice).Collection(existing => existing.Items).LoadAsync();
            foreach (var group in invoice.Items.GroupBy(item => item.ProductId))
            {
                var quantity = group.Sum(item => item.Quantity);
                var affected = await db.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE Products SET StockQuantity = StockQuantity + {quantity}, StockVersion = StockVersion + 1 WHERE ProductId = {group.Key}");
                if (affected != 1)
                {
                    throw new InvalidOperationException("Stock could not be restored; the invoice was not cancelled.");
                }
            }
        }
        else if (invoice.Status != InvoiceStatus.Draft)
        {
            throw new InvalidOperationException("This invoice status cannot be cancelled.");
        }

        invoice.Status = InvoiceStatus.Cancelled;
        invoice.CancelledAtUtc = DateTime.UtcNow;
        invoice.CancellationReason = reason.Trim();
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private async Task<Invoice?> LockInvoiceAsync(int invoiceId)
    {
        var invoices = await db.Invoices
            .FromSqlInterpolated($"SELECT * FROM Invoices WHERE InvoiceId = {invoiceId} FOR UPDATE")
            .ToListAsync();
        return invoices.SingleOrDefault();
    }

    private async Task<Invoice> BuildInvoiceAsync(InvoiceCreateViewModel input, string userId)
    {
        if (input.Items.Count == 0)
        {
            throw new InvalidOperationException("Add at least one product to the invoice.");
        }
        if (input.Items.Count > 100)
        {
            throw new InvalidOperationException("An invoice can contain no more than 100 product lines.");
        }

        var customer = await db.Customers
            .FirstOrDefaultAsync(item => item.CustomerId == input.CustomerId && item.IsActive);
        if (customer is null)
        {
            throw new InvalidOperationException("Choose an active customer.");
        }

        if (input.Items.Any(item => item.ProductId <= 0 || item.Quantity <= 0))
        {
            throw new InvalidOperationException("Select a product and enter a positive quantity for every line.");
        }

        var quantities = new Dictionary<int, int>();
        foreach (var group in input.Items.GroupBy(item => item.ProductId))
        {
            var totalQuantity = group.Sum(item => (long)item.Quantity);
            if (totalQuantity > 100000)
            {
                throw new InvalidOperationException("The total quantity of a product cannot exceed 100,000 per invoice.");
            }

            quantities[group.Key] = (int)totalQuantity;
        }
        var products = await db.Products
            .Where(product => quantities.Keys.Contains(product.ProductId) && product.IsActive)
            .ToDictionaryAsync(product => product.ProductId);

        if (products.Count != quantities.Count)
        {
            throw new InvalidOperationException("One or more selected products are inactive or no longer available.");
        }

        var invoice = new Invoice
        {
            CustomerId = customer.CustomerId,
            CustomerNameSnapshot = customer.Name,
            BillingAddressSnapshot = customer.BillingAddress,
            CustomerGstinSnapshot = customer.Gstin,
            CreatedByUserId = userId,
            Status = InvoiceStatus.Draft
        };

        foreach (var (productId, quantity) in quantities)
        {
            var product = products[productId];
            if (!AllowedGstRates.Contains(product.GstRate))
            {
                throw new InvalidOperationException($"{product.Name} has an unsupported GST rate.");
            }

            var subtotal = RoundMoney(product.UnitPrice * quantity);
            var gst = RoundMoney(subtotal * product.GstRate / 100m);
            if (subtotal > MaximumMoney || gst > MaximumMoney || subtotal + gst > MaximumMoney)
            {
                throw new InvalidOperationException($"{product.Name} exceeds the maximum supported invoice amount.");
            }

            invoice.Items.Add(new InvoiceItem
            {
                ProductId = product.ProductId,
                ProductNameSnapshot = product.Name,
                SkuSnapshot = product.Sku,
                Quantity = quantity,
                UnitPrice = product.UnitPrice,
                GstRate = product.GstRate,
                Subtotal = subtotal,
                GstAmount = gst,
                LineTotal = subtotal + gst
            });
        }

        invoice.Subtotal = invoice.Items.Sum(item => item.Subtotal);
        invoice.GstTotal = invoice.Items.Sum(item => item.GstAmount);
        invoice.GrandTotal = invoice.Items.Sum(item => item.LineTotal);
        if (invoice.Subtotal > MaximumMoney || invoice.GstTotal > MaximumMoney ||
            invoice.GrandTotal > MaximumMoney)
        {
            throw new InvalidOperationException("The invoice total exceeds the maximum supported amount.");
        }

        return invoice;
    }

    private static decimal RoundMoney(decimal amount) =>
        decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
}
