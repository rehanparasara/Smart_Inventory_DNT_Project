namespace SmartInventory.ViewModels;

/// <summary>Everything the dashboard page shows in one model.</summary>
public class DashboardViewModel
{
    public decimal TodaySales { get; set; }
    public int TodayInvoices { get; set; }
    public decimal MonthSales { get; set; }
    public int MonthInvoices { get; set; }
    public int TotalProducts { get; set; }
    public int TotalCustomers { get; set; }
    public int LowStockCount { get; set; }
    public decimal TotalStockValue { get; set; }

    public List<LowStockRow> LowStock { get; set; } = new();
    public List<LabelValuePoint> SalesLast7Days { get; set; } = new();
    public List<LabelValuePoint> TopProducts { get; set; } = new();
    public List<RecentInvoiceRow> RecentInvoices { get; set; } = new();
}

public class LowStockRow
{
    public int ProductId { get; set; }
    public string SKU { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int StockQty { get; set; }
    public int ReorderLevel { get; set; }
}

public class LabelValuePoint
{
    public string Label { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public int Count { get; set; }
}

public class RecentInvoiceRow
{
    public int InvoiceId { get; set; }
    public string InvoiceNo { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; }
    public string? CustomerName { get; set; }
    public decimal GrandTotal { get; set; }
    public string BilledByName { get; set; } = string.Empty;
}
