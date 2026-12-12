using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SalesBillingSystem.Models;

namespace SalesBillingSystem.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Customer>()
            .HasIndex(customer => customer.Name);

        builder.Entity<Product>()
            .HasIndex(product => product.Sku)
            .IsUnique();
        builder.Entity<Product>()
            .Property(product => product.StockVersion)
            .IsConcurrencyToken();
        builder.Entity<Product>()
            .Property(product => product.UnitPrice)
            .HasPrecision(18, 2);
        builder.Entity<Product>()
            .Property(product => product.GstRate)
            .HasPrecision(5, 2);

        builder.Entity<Invoice>()
            .HasIndex(invoice => invoice.InvoiceNumber)
            .IsUnique();
        builder.Entity<Invoice>()
            .Property(invoice => invoice.Subtotal)
            .HasPrecision(18, 2);
        builder.Entity<Invoice>()
            .Property(invoice => invoice.GstTotal)
            .HasPrecision(18, 2);
        builder.Entity<Invoice>()
            .Property(invoice => invoice.GrandTotal)
            .HasPrecision(18, 2);
        builder.Entity<Invoice>()
            .HasOne(invoice => invoice.Customer)
            .WithMany(customer => customer.Invoices)
            .HasForeignKey(invoice => invoice.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Invoice>()
            .HasOne(invoice => invoice.CreatedByUser)
            .WithMany()
            .HasForeignKey(invoice => invoice.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<InvoiceItem>()
            .Property(item => item.UnitPrice)
            .HasPrecision(18, 2);
        builder.Entity<InvoiceItem>()
            .Property(item => item.GstRate)
            .HasPrecision(5, 2);
        builder.Entity<InvoiceItem>()
            .Property(item => item.Subtotal)
            .HasPrecision(18, 2);
        builder.Entity<InvoiceItem>()
            .Property(item => item.GstAmount)
            .HasPrecision(18, 2);
        builder.Entity<InvoiceItem>()
            .Property(item => item.LineTotal)
            .HasPrecision(18, 2);
        builder.Entity<InvoiceItem>()
            .HasOne(item => item.Product)
            .WithMany()
            .HasForeignKey(item => item.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Payment>()
            .Property(payment => payment.Amount)
            .HasPrecision(18, 2);
    }
}
