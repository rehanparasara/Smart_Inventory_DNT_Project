using Microsoft.AspNetCore.Mvc;
using SmartInventory.Common;
using SmartInventory.Filters;
using SmartInventory.Models;
using SmartInventory.Repositories;

namespace SmartInventory.Controllers;

public class AccountController : Controller
{
    private readonly UserRepository _users;

    public AccountController(UserRepository users) => _users = users;

    [SkipSessionAuthorize]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        // Already signed in? Go straight to the dashboard.
        if (HttpContext.Session.GetInt32(SD.SessionUserId) is not null)
            return RedirectToAction("Index", "Home");

        var model = new LoginViewModel { ReturnUrl = returnUrl };
        return View(model);
    }

    [SkipSessionAuthorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = _users.GetByUsername(model.Username);
        if (user is null || !user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "Invalid username or password.");
            return View(model);
        }

        // Hash the entered password with the user's salt and compare safely.
        var computedHash = SecurityHelper.HashPassword(model.Password, user.Salt!);
        if (!SecurityHelper.SafeEquals(computedHash, user.PasswordHash!))
        {
            ModelState.AddModelError(string.Empty, "Invalid username or password.");
            return View(model);
        }

        // ----- Success: store identity in session -----
        HttpContext.Session.SetInt32(SD.SessionUserId, user.UserId);
        HttpContext.Session.SetString(SD.SessionUserName, user.Username);
        HttpContext.Session.SetString(SD.SessionFullName, user.FullName);
        HttpContext.Session.SetString(SD.SessionRole, user.Role);

        TempData["success"] = $"Welcome, {user.FullName}! You are signed in as {user.Role}.";

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);

        return RedirectToAction("Index", "Home");
    }

    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        TempData["success"] = "You have been signed out.";
        return RedirectToAction("Login");
    }

    [SkipSessionAuthorize]
    public IActionResult AccessDenied() => View();
}
