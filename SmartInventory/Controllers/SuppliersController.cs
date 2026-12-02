using Microsoft.AspNetCore.Mvc;
using SmartInventory.Filters;
using SmartInventory.Models;
using SmartInventory.Repositories;

namespace SmartInventory.Controllers;

[SessionAuthorize(SD.RoleAdmin)]
public class SuppliersController : Controller
{
    private readonly SupplierRepository _suppliers;

    public SuppliersController(SupplierRepository suppliers) => _suppliers = suppliers;

    public IActionResult Index() => View(_suppliers.GetAll());

    [HttpGet]
    public IActionResult Upsert(int? id)
    {
        var supplier = id is > 0 ? _suppliers.GetById(id.Value) ?? new Supplier() : new Supplier();
        return View(supplier);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Upsert(Supplier supplier)
    {
        if (!ModelState.IsValid) return View(supplier);

        _suppliers.Save(supplier);
        TempData["success"] = supplier.SupplierId > 0
            ? "Supplier updated successfully."
            : "Supplier created successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        var ok = _suppliers.Delete(id);
        TempData[ok ? "success" : "error"] = ok
            ? "Supplier deleted."
            : "Cannot delete: this supplier is linked to products.";
        return RedirectToAction(nameof(Index));
    }
}
