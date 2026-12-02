using Microsoft.AspNetCore.Mvc;
using SmartInventory.Filters;
using SmartInventory.Repositories;

namespace SmartInventory.Controllers;

[SessionAuthorize]
public class InvoicesController : Controller
{
    private readonly InvoiceRepository _invoices;

    public InvoicesController(InvoiceRepository invoices) => _invoices = invoices;

    public IActionResult Index(DateTime? from, DateTime? to, string? invoiceNo)
    {
        var fromDate = from ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var toDate = to ?? DateTime.Today;
        if (fromDate > toDate) (fromDate, toDate) = (toDate, fromDate);

        ViewBag.From = fromDate.ToString("yyyy-MM-dd");
        ViewBag.To = toDate.ToString("yyyy-MM-dd");
        ViewBag.InvoiceNo = invoiceNo;
        return View(_invoices.List(fromDate, toDate, invoiceNo));
    }

    /// <summary>Printable GST invoice (this page is what the customer receives).</summary>
    public IActionResult Details(int id)
    {
        var invoice = _invoices.GetById(id);
        if (invoice is null) return NotFound();
        return View(invoice);
    }
}
