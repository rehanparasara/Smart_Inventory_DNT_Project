using System.Data;
using Microsoft.Data.SqlClient;
using SmartInventory.DataAccess;
using SmartInventory.ViewModels;

namespace SmartInventory.Repositories;

public class DashboardRepository
{
    private readonly Db _db;
    public DashboardRepository(Db db) => _db = db;

    public DashboardViewModel Build()
    {
        var model = new DashboardViewModel();

        // 1) Summary counters — one stored procedure, one row.
        var summary = _db.ExecuteDataTable("usp_Dashboard_Summary");
        if (summary.Rows.Count > 0)
        {
            var row = summary.Rows[0];
            model.TodaySales = Db.Get<decimal>(row, "TodaySales");
            model.TodayInvoices = Db.Get<int>(row, "TodayInvoices");
            model.MonthSales = Db.Get<decimal>(row, "MonthSales");
            model.MonthInvoices = Db.Get<int>(row, "MonthInvoices");
            model.TotalProducts = Db.Get<int>(row, "TotalProducts");
            model.TotalCustomers = Db.Get<int>(row, "TotalCustomers");
            model.LowStockCount = Db.Get<int>(row, "LowStockCount");
            model.TotalStockValue = Db.Get<decimal>(row, "TotalStockValue");
        }

        // 2) Sales trend of the last 7 days — fill missing days with zero.
        var salesByDate = new Dictionary<DateTime, (decimal Sales, int Invoices)>();
        foreach (DataRow row in _db.ExecuteDataTable("usp_Dashboard_Last7Days").Rows)
        {
            var date = Db.Get<DateTime>(row, "SaleDate").Date;
            salesByDate[date] = (Db.Get<decimal>(row, "Sales"), Db.Get<int>(row, "Invoices"));
        }
        for (var i = 6; i >= 0; i--)
        {
            var date = DateTime.Today.AddDays(-i);
            var (sales, invoices) = salesByDate.TryGetValue(date, out var v) ? v : (0m, 0);
            model.SalesLast7Days.Add(new LabelValuePoint
            {
                Label = date.ToString("dd MMM"),
                Value = sales,
                Count = invoices,
            });
        }

        // 3) Top 5 products this month.
        foreach (DataRow row in _db.ExecuteDataTable("usp_Report_TopProducts",
                     new SqlParameter("@FromDate", new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1)),
                     new SqlParameter("@ToDate", DateTime.Today.AddDays(1).AddSeconds(-1)),
                     new SqlParameter("@TopN", 5)).Rows)
        {
            model.TopProducts.Add(new LabelValuePoint
            {
                Label = Db.GetString(row, "ProductName"),
                Value = Db.Get<decimal>(row, "SalesAmount"),
                Count = Db.Get<int>(row, "QtySold"),
            });
        }

        // 4) Recent invoices.
        foreach (DataRow row in _db.ExecuteDataTable("usp_Dashboard_RecentInvoices",
                     new SqlParameter("@TopN", 8)).Rows)
        {
            model.RecentInvoices.Add(new RecentInvoiceRow
            {
                InvoiceId = Db.Get<int>(row, "InvoiceId"),
                InvoiceNo = Db.GetString(row, "InvoiceNo"),
                InvoiceDate = Db.Get<DateTime>(row, "InvoiceDate"),
                CustomerName = Db.Get<string?>(row, "CustomerName"),
                GrandTotal = Db.Get<decimal>(row, "GrandTotal"),
                BilledByName = Db.GetString(row, "BilledByName"),
            });
        }

        return model;
    }
}
