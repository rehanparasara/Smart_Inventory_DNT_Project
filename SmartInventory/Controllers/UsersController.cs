using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SmartInventory.Common;
using SmartInventory.Filters;
using SmartInventory.Models;
using SmartInventory.Repositories;

namespace SmartInventory.Controllers;

/// <summary>Admin-only user management (create cashiers/admins, toggle access).</summary>
[SessionAuthorize(SD.RoleAdmin)]
public class UsersController : Controller
{
    private readonly UserRepository _users;

    public UsersController(UserRepository users) => _users = users;

    public IActionResult Index() => View(_users.GetAll());

    [HttpGet]
    public IActionResult Create() => View(new CreateUserViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(CreateUserViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        if (_users.GetByUsername(model.Username) is not null)
        {
            ModelState.AddModelError(nameof(model.Username), "This username is already taken.");
            return View(model);
        }

        _users.Create(new User
        {
            Username = model.Username,
            FullName = model.FullName,
            Email = model.Email,
            Role = model.Role,
        }, model.Password);

        TempData["success"] = $"User '{model.Username}' created as {model.Role}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ToggleActive(int id, bool isActive)
    {
        if (id == (HttpContext.Session.GetInt32(SD.SessionUserId) ?? 0))
        {
            TempData["error"] = "You cannot deactivate your own account.";
            return RedirectToAction(nameof(Index));
        }
        _users.ToggleActive(id, isActive);
        TempData["success"] = isActive ? "User activated." : "User deactivated.";
        return RedirectToAction(nameof(Index));
    }
}
