using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SmartInventory.Filters;
using SmartInventory.Models;
using SmartInventory.Repositories;

namespace SmartInventory.Controllers;

[SessionAuthorize(SD.RoleAdmin)]
public class ProductsController : Controller
{
    private readonly ProductRepository _products;
    private readonly CategoryRepository _categories;
    private readonly SupplierRepository _suppliers;

    public ProductsController(ProductRepository products, CategoryRepository categories,
        SupplierRepository suppliers)
    {
        _products = products;
        _categories = categories;
        _suppliers = suppliers;
    }

    public IActionResult Index(string? search, int? categoryId, bool lowStock = false)
    {
        var products = _products.Search(search, categoryId ?? 0);
        if (lowStock) products = products.Where(p => p.IsLowStock).ToList();

        ViewBag.Search = search;
        ViewBag.CategoryId = categoryId ?? 0;
        ViewBag.LowStock = lowStock;
        ViewBag.CategoryOptions = new SelectList(_categories.GetAll(), "CategoryId", "Name");
        return View(products);
    }

    [HttpGet]
    public IActionResult Upsert(int? id)
    {
        PopulateDropdowns();
        var product = id is > 0
            ? _products.GetById(id.Value) ?? new Product()
            : new Product { Unit = "Pcs", GSTPercentage = 18, ReorderLevel = 10 };

        ViewBag.OpeningStock = product.ProductId == 0 ? 0 : (int?)null;
        return View(product);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Upsert(Product product, int openingStock)
    {
        if (!ModelState.IsValid)
        {
            PopulateDropdowns();
            ViewBag.OpeningStock = product.ProductId == 0 ? 0 : (int?)null;
            return View(product);
        }

        var userId = HttpContext.Session.GetInt32(SD.SessionUserId) ?? 0;
        _products.Save(product, openingStock, userId);

        TempData["success"] = product.ProductId > 0
            ? "Product updated successfully."
            : "Product created successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        var ok = _products.SoftDelete(id);
        TempData[ok ? "success" : "error"] = ok
            ? "Product deactivated (soft delete keeps old invoices intact)."
            : "Could not deactivate the product.";
        return RedirectToAction(nameof(Index));
    }

    private void PopulateDropdowns()
    {
        ViewBag.CategoryOptions = new SelectList(_categories.GetAll(), "CategoryId", "Name");
        ViewBag.SupplierOptions = new SelectList(_suppliers.GetAll(), "SupplierId", "Name");
        ViewBag.GstOptions = new SelectList(new[]
        {
            new { Value = 0m, Text = "0% (exempt)" },
            new { Value = 5m, Text = "5%" },
            new { Value = 12m, Text = "12%" },
            new { Value = 18m, Text = "18%" },
            new { Value = 28m, Text = "28%" },
        }, "Value", "Text");
    }
}
