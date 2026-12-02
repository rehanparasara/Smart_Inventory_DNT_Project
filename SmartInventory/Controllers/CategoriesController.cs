using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SmartInventory.Filters;
using SmartInventory.Models;
using SmartInventory.Repositories;

namespace SmartInventory.Controllers;

[SessionAuthorize(SD.RoleAdmin)]
public class CategoriesController : Controller
{
    private readonly CategoryRepository _categories;

    public CategoriesController(CategoryRepository categories) => _categories = categories;

    public IActionResult Index()
    {
        return View(_categories.GetAll());
    }

    [HttpGet]
    public IActionResult Upsert(int? id)
    {
        var category = id is > 0 ? _categories.GetById(id.Value) ?? new Category() : new Category();
        return View(category);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Upsert(Category category)
    {
        if (!ModelState.IsValid) return View(category);

        _categories.Save(category);
        TempData["success"] = category.CategoryId > 0
            ? "Category updated successfully."
            : "Category created successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        var ok = _categories.Delete(id);
        TempData[ok ? "success" : "error"] = ok
            ? "Category deleted."
            : "Cannot delete: this category is used by one or more products.";
        return RedirectToAction(nameof(Index));
    }
}
