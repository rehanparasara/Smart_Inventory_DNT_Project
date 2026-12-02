using System.Data;
using Microsoft.Data.SqlClient;
using SmartInventory.DataAccess;
using SmartInventory.ViewModels;

namespace SmartInventory.Repositories;

public class ReportRepository
{
    private readonly Db _db;
    public ReportRepository(Db db) => _db = db;

    public ReportViewModel Build(DateTime fromDate, DateTime toDate)
    {
        var model = new ReportViewModel { FromDate = fromDate.Date, ToDate = toDate.Date };

        foreach (DataRow row in _db.ExecuteDataTable("usp_Report_DailySales",
                     new SqlParameter("@FromDate", fromDate.Date),
                     new SqlParameter("@ToDate", toDate.Date.AddDays(1).AddSeconds(-1))).Rows)
        {
            model.DailySales.Add(new DailySalesRow
            {
                SaleDate = Db.Get<DateTime>(row, "SaleDate"),
                Invoices = Db.Get<int>(row, "Invoices"),
                Sales = Db.Get<decimal>(row, "Sales"),
            });
        }

        foreach (DataRow row in _db.ExecuteDataTable("usp_Report_TopProducts",
                     new SqlParameter("@FromDate", fromDate.Date),
                     new SqlParameter("@ToDate", toDate.Date.AddDays(1).AddSeconds(-1)),
                     new SqlParameter("@TopN", 10)).Rows)
        {
            model.TopProducts.Add(new TopProductRow
            {
                ProductName = Db.GetString(row, "ProductName"),
                QtySold = Db.Get<int>(row, "QtySold"),
                SalesAmount = Db.Get<decimal>(row, "SalesAmount"),
            });
        }

        foreach (DataRow row in _db.ExecuteDataTable("usp_Report_CategorySales",
                     new SqlParameter("@FromDate", fromDate.Date),
                     new SqlParameter("@ToDate", toDate.Date.AddDays(1).AddSeconds(-1))).Rows)
        {
            model.CategorySales.Add(new CategorySalesRow
            {
                CategoryName = Db.GetString(row, "CategoryName"),
                SalesAmount = Db.Get<decimal>(row, "SalesAmount"),
            });
        }

        foreach (DataRow row in _db.ExecuteDataTable("usp_Report_PaymentModes",
                     new SqlParameter("@FromDate", fromDate.Date),
                     new SqlParameter("@ToDate", toDate.Date.AddDays(1).AddSeconds(-1))).Rows)
        {
            model.PaymentModes.Add(new PaymentModeRow
            {
                PaymentMode = Db.GetString(row, "PaymentMode"),
                Invoices = Db.Get<int>(row, "Invoices"),
                Amount = Db.Get<decimal>(row, "Amount"),
            });
        }

        model.TotalInvoices = model.DailySales.Sum(d => d.Invoices);
        model.TotalSales = model.DailySales.Sum(d => d.Sales);
        return model;
    }
}
