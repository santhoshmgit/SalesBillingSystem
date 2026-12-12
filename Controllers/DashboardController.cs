using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalesBillingSystem.Services;

namespace SalesBillingSystem.Controllers;

[Authorize]
public class DashboardController(DashboardService dashboardService) : Controller
{
    public async Task<IActionResult> Index() => View(await dashboardService.GetAsync());
}
