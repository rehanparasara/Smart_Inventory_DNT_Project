using System.Text;
using Microsoft.AspNetCore.Mvc;
using SmartInventory.Filters;
using SmartInventory.Repositories;

namespace SmartInventory.Controllers;

/// <summary>Sales reports with Chart.js visualisations and CSV export (Admin only).</summary>
[SessionAuthorize(SD.RoleAdmin)]
public class ReportsController : Controller
{
    private readonly ReportRepository _reports;

    public ReportsController(ReportRepository reports) => _reports = reports;

    public IActionResult Index(DateTime? from, DateTime? to)
    {
        var fromDate = from ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var toDate = to ?? DateTime.Today;
        if (fromDate > toDate) (fromDate, toDate) = (toDate, fromDate);

        ViewBag.From = fromDate.ToString("yyyy-MM-dd");
        ViewBag.To = toDate.ToString("yyyy-MM-dd");
        return View(_reports.Build(fromDate, toDate));
    }

    /// <summary>CSV export of any report block: daily / products / category / payment.</summary>
    [HttpGet]
    public IActionResult ExportCsv(string type, DateTime from, DateTime to)
    {
        var model = _reports.Build(from, to);
        var csv = new StringBuilder();
        string fileName;

        switch (type?.ToLowerInvariant())
        {
            case "products":
                csv.AppendLine("Product Name,Qty Sold,Sales Amount");
                foreach (var r in model.TopProducts)
                    csv.AppendLine($"\"{r.ProductName}\",{r.QtySold},{r.SalesAmount:F2}");
                fileName = "top_products.csv";
                break;

            case "category":
                csv.AppendLine("Category,Sales Amount");
                foreach (var r in model.CategorySales)
                    csv.AppendLine($"\"{r.CategoryName}\",{r.SalesAmount:F2}");
                fileName = "category_sales.csv";
                break;

            case "payment":
                csv.AppendLine("Payment Mode,Invoices,Amount");
                foreach (var r in model.PaymentModes)
                    csv.AppendLine($"{r.PaymentMode},{r.Invoices},{r.Amount:F2}");
                fileName = "payment_modes.csv";
                break;

            default:
                csv.AppendLine("Date,Invoices,Sales Amount");
                foreach (var r in model.DailySales)
                    csv.AppendLine($"{r.SaleDate:yyyy-MM-dd},{r.Invoices},{r.Sales:F2}");
                fileName = "daily_sales.csv";
                break;
        }

        return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", fileName);
    }
}
