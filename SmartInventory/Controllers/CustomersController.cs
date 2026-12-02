using Microsoft.AspNetCore.Mvc;
using SmartInventory.Common;
using SmartInventory.Filters;
using SmartInventory.Models;
using SmartInventory.Repositories;

namespace SmartInventory.Controllers;

[SessionAuthorize]
public class CustomersController : Controller
{
    private readonly CustomerRepository _customers;

    public CustomersController(CustomerRepository customers) => _customers = customers;

    public IActionResult Index(string? search)
    {
        ViewBag.Search = search;
        return View(_customers.Search(search));
    }

    [HttpGet]
    public IActionResult Upsert(int? id)
    {
        var customer = id is > 0 ? _customers.GetById(id.Value) ?? new Customer() : new Customer();
        return View(customer);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Upsert(Customer customer)
    {
        if (!ModelState.IsValid) return View(customer);

        _customers.Save(customer);
        TempData["success"] = customer.CustomerId > 0
            ? "Customer updated successfully."
            : "Customer created successfully.";
        return RedirectToAction(nameof(Index));
    }

    [SessionAuthorize(SD.RoleAdmin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        var ok = _customers.Delete(id);
        TempData[ok ? "success" : "error"] = ok
            ? "Customer deleted."
            : "Cannot delete: this customer already has invoices.";
        return RedirectToAction(nameof(Index));
    }
}
