using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SalesBillingSystem.Models;
using SalesBillingSystem.Models.ViewModels;

namespace SalesBillingSystem.Controllers;

[Authorize(Roles = Roles.Administrator)]
public class UsersController(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        var users = await userManager.Users
            .OrderBy(user => user.Email)
            .ToListAsync();
        var model = new List<UserListItemViewModel>();
        foreach (var user in users)
        {
            model.Add(new UserListItemViewModel
            {
                User = user,
                RoleNames = string.Join(", ", await userManager.GetRolesAsync(user)),
                IsLocked = user.LockoutEnd > DateTimeOffset.UtcNow
            });
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> EditRole(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        var roles = await userManager.GetRolesAsync(user);
        return View(new EditUserRoleViewModel
        {
            UserId = user.Id,
            DisplayName = user.DisplayName,
            Email = user.Email ?? string.Empty,
            Role = roles.FirstOrDefault() ?? Roles.SalesClerk
        });
    }

    [HttpPost]
    public async Task<IActionResult> EditRole(EditUserRoleViewModel model)
    {
        var user = await userManager.FindByIdAsync(model.UserId);
        if (user is null)
        {
            return NotFound();
        }

        if (model.Role != Roles.Administrator && model.Role != Roles.SalesClerk)
        {
            ModelState.AddModelError(nameof(model.Role), "Choose a valid role.");
        }

        var currentRoles = await userManager.GetRolesAsync(user);
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (currentUserId == user.Id &&
            currentRoles.Contains(Roles.Administrator) &&
            model.Role != Roles.Administrator)
        {
            ModelState.AddModelError(nameof(model.Role), "You cannot remove your own Administrator role.");
        }
        else if (currentRoles.Contains(Roles.Administrator) && model.Role != Roles.Administrator &&
                 !await HasOtherActiveAdministratorAsync(user.Id))
        {
            ModelState.AddModelError(nameof(model.Role), "The application must retain at least one active Administrator.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (!await roleManager.RoleExistsAsync(model.Role))
        {
            return Problem("The selected role is not configured.");
        }

        var removeResult = await userManager.RemoveFromRolesAsync(user, currentRoles);
        if (!removeResult.Succeeded)
        {
            AddErrors(removeResult);
            return View(model);
        }

        var addResult = await userManager.AddToRoleAsync(user, model.Role);
        if (!addResult.Succeeded)
        {
            var restoreResult = await userManager.AddToRolesAsync(user, currentRoles);
            AddErrors(addResult);
            if (!restoreResult.Succeeded)
            {
                return Problem("The role update failed and the previous role could not be restored.");
            }

            return View(model);
        }

        TempData["Success"] = "User role updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ToggleLockout(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        if (User.FindFirstValue(ClaimTypes.NameIdentifier) == user.Id)
        {
            TempData["Error"] = "You cannot lock your own account.";
            return RedirectToAction(nameof(Index));
        }

        var roles = await userManager.GetRolesAsync(user);
        var now = DateTimeOffset.UtcNow;
        var willLock = user.LockoutEnd is null || user.LockoutEnd <= now;
        if (willLock && roles.Contains(Roles.Administrator) &&
            !await HasOtherActiveAdministratorAsync(user.Id))
        {
            TempData["Error"] = "The application must retain at least one active Administrator.";
            return RedirectToAction(nameof(Index));
        }

        user.LockoutEnabled = true;
        user.LockoutEnd = user.LockoutEnd > DateTimeOffset.UtcNow
            ? null
            : DateTimeOffset.UtcNow.AddYears(100);
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            TempData["Error"] = string.Join("; ", result.Errors.Select(error => error.Description));
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = user.LockoutEnd.HasValue
            ? "User account locked."
            : "User account unlocked.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Create() => View(new CreateUserViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(CreateUserViewModel model)
    {
        if (model.Role != Roles.Administrator && model.Role != Roles.SalesClerk)
        {
            ModelState.AddModelError(nameof(model.Role), "Choose a valid role.");
        }
        else if (!await roleManager.RoleExistsAsync(model.Role))
        {
            ModelState.AddModelError(nameof(model.Role), "The selected role is not configured.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            DisplayName = model.DisplayName.Trim(),
            EmailConfirmed = true
        };
        var createResult = await userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        var roleResult = await userManager.AddToRoleAsync(user, model.Role);
        if (!roleResult.Succeeded)
        {
            foreach (var error in roleResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            var deleteResult = await userManager.DeleteAsync(user);
            if (!deleteResult.Succeeded)
            {
                return Problem("The role assignment failed and the new account could not be removed.");
            }

            return View(model);
        }

        TempData["Success"] = "User created.";
        return RedirectToAction(nameof(Index));
    }

    private void AddErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
    }

    private async Task<bool> HasOtherActiveAdministratorAsync(string excludedUserId)
    {
        var now = DateTimeOffset.UtcNow;
        var administrators = await userManager.GetUsersInRoleAsync(Roles.Administrator);
        return administrators.Any(admin =>
            admin.Id != excludedUserId &&
            (admin.LockoutEnd is null || admin.LockoutEnd <= now));
    }
}
