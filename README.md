# Sales & Billing Management System

ASP.NET Core MVC (.NET 10), EF Core, MySQL 8, and ASP.NET Core Identity.

## Database setup

Create the `sales_billing` database in MySQL with UTF-8 (`utf8mb4`) using a local MySQL administrator account. Create a dedicated application user rather than using `root`. The user must be able to connect to this database, read and write application data, and apply EF Core migrations (create/alter tables and indexes). Do not put database passwords in this repository.

Initialize the project’s User Secrets store once if it has not already been initialized, then set values locally (substitute your own values; never commit them):

```text
dotnet user-secrets init # only if the project does not already have a UserSecretsId
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=sales_billing;User Id=<application-user>;Password=<local-secret>;"
dotnet user-secrets set "BootstrapAdmin:Email" "<administrator-email>"
dotnet user-secrets set "BootstrapAdmin:Password" "<strong-local-password>"
```

In Development, ASP.NET Core loads User Secrets automatically. EF Core design-time commands use the same Development configuration when `ASPNETCORE_ENVIRONMENT=Development` is set. Environment variables can override User Secrets for deployment. Secrets are not written to `appsettings.json`.

The application automatically applies pending migrations when it starts. To inspect or apply migrations explicitly during development:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet tool restore
dotnet tool run dotnet-ef migrations list
dotnet tool run dotnet-ef database update
```

## Initial administrator

The configured bootstrap account receives the Administrator role if it does not already have it. It is created only when the configured email is not already registered; an existing account's password is not reset. Identity stores a password hash. Administrators can create staff accounts from **Users**.

## Run

From the project directory:

```powershell
dotnet restore
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run
```

The application requires a reachable MySQL 8 database and the connection string above. If configuration is missing, startup reports which configuration key is required.

The MVC project does not currently contain a dedicated automated test project. Run `dotnet test SalesBillingSystem.csproj` after adding one; use the browser or HTTP client for manual workflow verification.

## Business rules

- Prices are entered before GST. Supported GST rates are 5%, 12%, 18%, and 28%.
- Draft invoices do not change stock. Issuing an invoice checks and reduces stock in a database transaction.
- Cancelling an issued invoice restores stock in a transaction. An invoice with any recorded payment cannot be cancelled.
- Payment methods are Cash, UPI, Card, and Bank Transfer. Multiple payments are allowed up to the invoice total.
- Currency display is INR. This starter business application does not implement jurisdiction-specific CGST/SGST versus IGST invoice splitting or tax filing.
