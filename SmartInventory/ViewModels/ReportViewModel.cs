using System.ComponentModel.DataAnnotations;

namespace SmartInventory.ViewModels;

/// <summary>View model for the Reports page (Admin only).</summary>
public class ReportViewModel
{
    [DataType(DataType.Date)]
    public DateTime FromDate { get; set; } = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

    [DataType(DataType.Date)]
    public DateTime ToDate { get; set; } = DateTime.Today;

    public List<DailySalesRow> DailySales { get; set; } = new();
    public List<TopProductRow> TopProducts { get; set; } = new();
    public List<CategorySalesRow> CategorySales { get; set; } = new();
    public List<PaymentModeRow> PaymentModes { get; set; } = new();

    public int TotalInvoices { get; set; }
    public decimal TotalSales { get; set; }
}

public class DailySalesRow
{
    public DateTime SaleDate { get; set; }
    public int Invoices { get; set; }
    public decimal Sales { get; set; }
}

public class TopProductRow
{
    public string ProductName { get; set; } = string.Empty;
    public int QtySold { get; set; }
    public decimal SalesAmount { get; set; }
}

public class CategorySalesRow
{
    public string CategoryName { get; set; } = string.Empty;
    public decimal SalesAmount { get; set; }
}

public class PaymentModeRow
{
    public string PaymentMode { get; set; } = string.Empty;
    public int Invoices { get; set; }
    public decimal Amount { get; set; }
}
