using System.Data;
using Microsoft.EntityFrameworkCore;
using SalesBillingSystem.Data;
using SalesBillingSystem.Models;

namespace SalesBillingSystem.Services;

public class PaymentService(ApplicationDbContext db)
{
    public async Task<decimal> RecordPaymentAsync(
        int invoiceId,
        decimal amount,
        PaymentMethod method,
        string? reference)
    {
        if (amount <= 0 || decimal.Round(amount, 2) != amount)
        {
            throw new InvalidOperationException("Payment must be a positive amount with no more than two decimal places.");
        }

        if (!Enum.IsDefined(method))
        {
            throw new InvalidOperationException("Choose a supported payment method.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        var invoices = await db.Invoices
            .FromSqlInterpolated($"SELECT * FROM Invoices WHERE InvoiceId = {invoiceId} FOR UPDATE")
            .ToListAsync();
        var invoice = invoices.SingleOrDefault();

        if (invoice is null || invoice.Status != InvoiceStatus.Issued)
        {
            throw new InvalidOperationException("Payments can only be recorded for issued invoices.");
        }

        var paid = await db.Payments
            .Where(payment => payment.InvoiceId == invoiceId)
            .SumAsync(payment => (decimal?)payment.Amount) ?? 0m;
        var outstanding = invoice.GrandTotal - paid;
        if (amount > outstanding)
        {
            throw new InvalidOperationException($"Payment exceeds the outstanding balance of {outstanding:N2}.");
        }

        db.Payments.Add(new Payment
        {
            InvoiceId = invoiceId,
            Amount = amount,
            Method = method,
            Reference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim(),
            PaidAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return outstanding - amount;
    }
}
