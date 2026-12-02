using System.Data;
using System.Xml.Linq;
using Microsoft.Data.SqlClient;
using SmartInventory.DataAccess;
using SmartInventory.Models;
using SmartInventory.ViewModels;

namespace SmartInventory.Repositories;

public class InvoiceRepository
{
    private readonly Db _db;
    public InvoiceRepository(Db db) => _db = db;

    /// <summary>
    /// Saves one invoice atomically. All business amounts are already computed
    /// in C# (CartCalculator); the stored procedure performs everything inside a
    /// single SQL transaction: header insert, item insert, stock reduction,
    /// stock transaction log and customer loyalty update. If any product has
    /// insufficient stock the SP raises an error and the whole sale is rolled back.
    /// </summary>
    public (int InvoiceId, string InvoiceNo) SaveInvoice(BillingViewModel cart, int userId)
    {
        // Items travel to SQL Server as a small XML document (one round trip).
        var itemsXml = new XElement("Items",
            cart.Items.Select(i => new XElement("Item",
                new XAttribute("ProductId", i.ProductId),
                new XAttribute("Qty", i.Quantity),
                new XAttribute("UnitPrice", i.UnitPrice),
                new XAttribute("GST", i.GSTPercentage),
                new XAttribute("SubTotal", i.LineSubTotal),
                new XAttribute("Taxable", i.LineTaxable),
                new XAttribute("CGST", i.CGSTAmount),
                new XAttribute("SGST", i.SGSTAmount),
                new XAttribute("LineTotal", i.LineTotal)))).ToString(SaveOptions.DisableFormatting);

        var idParam = new SqlParameter("@InvoiceId", SqlDbType.Int) { Direction = ParameterDirection.Output };
        var noParam = new SqlParameter("@InvoiceNo", SqlDbType.NVarChar, 20) { Direction = ParameterDirection.Output };

        _db.ExecuteNonQuery("usp_Invoice_Save",
            idParam,
            noParam,
            new SqlParameter("@CustomerId", (object?)cart.CustomerId ?? DBNull.Value),
            new SqlParameter("@UserId", userId),
            new SqlParameter("@SubTotal", cart.SubTotal),
            new SqlParameter("@DiscountAmount", cart.DiscountApplied),
            new SqlParameter("@TaxableAmount", cart.TaxableAmount),
            new SqlParameter("@CGSTAmount", cart.CGSTAmount),
            new SqlParameter("@SGSTAmount", cart.SGSTAmount),
            new SqlParameter("@GrandTotal", cart.GrandTotal),
            new SqlParameter("@PaymentMode", cart.PaymentMode),
            new SqlParameter("@PointsEarned", cart.PointsEarned),
            new SqlParameter("@PointsRedeemed", cart.PointsToRedeem),
            new SqlParameter("@Notes", (object?)cart.Notes ?? DBNull.Value),
            new SqlParameter("@ItemsXml", SqlDbType.Xml) { Value = itemsXml });

        return ((int)idParam.Value!, (string)noParam.Value!);
    }

    /// <summary>Header + items in one call: the SP returns TWO result sets (DataSet).</summary>
    public Invoice? GetById(int invoiceId)
    {
        var ds = _db.ExecuteDataSet("usp_Invoice_GetById",
            new SqlParameter("@InvoiceId", invoiceId));
        if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0) return null;

        var h = ds.Tables[0].Rows[0];
        var invoice = new Invoice
        {
            InvoiceId = Db.Get<int>(h, "InvoiceId"),
            InvoiceNo = Db.GetString(h, "InvoiceNo"),
            CustomerId = Db.Get<int?>(h, "CustomerId"),
            CustomerName = Db.Get<string?>(h, "CustomerName"),
            CustomerPhone = Db.Get<string?>(h, "CustomerPhone"),
            UserId = Db.Get<int>(h, "UserId"),
            BilledByName = Db.GetString(h, "BilledByName"),
            InvoiceDate = Db.Get<DateTime>(h, "InvoiceDate"),
            SubTotal = Db.Get<decimal>(h, "SubTotal"),
            DiscountAmount = Db.Get<decimal>(h, "DiscountAmount"),
            TaxableAmount = Db.Get<decimal>(h, "TaxableAmount"),
            CGSTAmount = Db.Get<decimal>(h, "CGSTAmount"),
            SGSTAmount = Db.Get<decimal>(h, "SGSTAmount"),
            GrandTotal = Db.Get<decimal>(h, "GrandTotal"),
            PaymentMode = Db.GetString(h, "PaymentMode"),
            LoyaltyPointsEarned = Db.Get<int>(h, "LoyaltyPointsEarned"),
            LoyaltyPointsRedeemed = Db.Get<int>(h, "LoyaltyPointsRedeemed"),
            Notes = Db.Get<string?>(h, "Notes"),
        };

        if (ds.Tables.Count > 1)
        {
            foreach (DataRow row in ds.Tables[1].Rows)
            {
                invoice.Items.Add(new InvoiceItem
                {
                    InvoiceItemId = Db.Get<int>(row, "InvoiceItemId"),
                    ProductId = Db.Get<int>(row, "ProductId"),
                    ProductName = Db.GetString(row, "ProductName"),
                    SKU = Db.GetString(row, "SKU"),
                    Quantity = Db.Get<int>(row, "Quantity"),
                    UnitPrice = Db.Get<decimal>(row, "UnitPrice"),
                    GSTPercentage = Db.Get<decimal>(row, "GSTPercentage"),
                    LineSubTotal = Db.Get<decimal>(row, "LineSubTotal"),
                    LineTaxable = Db.Get<decimal>(row, "LineTaxable"),
                    CGSTAmount = Db.Get<decimal>(row, "CGSTAmount"),
                    SGSTAmount = Db.Get<decimal>(row, "SGSTAmount"),
                    LineTotal = Db.Get<decimal>(row, "LineTotal"),
                });
            }
        }
        return invoice;
    }

    public List<Invoice> List(DateTime fromDate, DateTime toDate, string? invoiceNo)
    {
        var list = new List<Invoice>();
        var table = _db.ExecuteDataTable("usp_Invoice_List",
            new SqlParameter("@FromDate", fromDate.Date),
            new SqlParameter("@ToDate", toDate.Date.AddDays(1).AddSeconds(-1)),
            new SqlParameter("@InvoiceNo", (object?)invoiceNo ?? DBNull.Value));
        foreach (DataRow row in table.Rows)
        {
            list.Add(new Invoice
            {
                InvoiceId = Db.Get<int>(row, "InvoiceId"),
                InvoiceNo = Db.GetString(row, "InvoiceNo"),
                InvoiceDate = Db.Get<DateTime>(row, "InvoiceDate"),
                CustomerName = Db.Get<string?>(row, "CustomerName"),
                BilledByName = Db.GetString(row, "BilledByName"),
                GrandTotal = Db.Get<decimal>(row, "GrandTotal"),
                PaymentMode = Db.GetString(row, "PaymentMode"),
            });
        }
        return list;
    }
}
