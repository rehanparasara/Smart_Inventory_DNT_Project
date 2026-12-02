using System.Data;
using Microsoft.Data.SqlClient;
using SmartInventory.Common;
using SmartInventory.DataAccess;
using SmartInventory.Models;

namespace SmartInventory.Repositories;

public class StockRepository
{
    private readonly Db _db;
    public StockRepository(Db db) => _db = db;

    /// <summary>Purchase entry: increases stock and writes an audited 'IN' transaction.</summary>
    public void AddStock(int productId, int quantity, string? referenceNo, string? remarks, int userId)
    {
        _db.ExecuteNonQuery("usp_Stock_Add",
            new SqlParameter("@ProductId", productId),
            new SqlParameter("@Quantity", quantity),
            new SqlParameter("@TxnType", SD.TxnIn),
            new SqlParameter("@ReferenceNo", (object?)referenceNo ?? DBNull.Value),
            new SqlParameter("@Remarks", (object?)remarks ?? DBNull.Value),
            new SqlParameter("@UserId", userId));
    }

    public List<StockTransaction> GetTransactions(int? productId)
    {
        var list = new List<StockTransaction>();
        var table = _db.ExecuteDataTable("usp_Stock_Transactions",
            new SqlParameter("@ProductId", (object?)productId ?? DBNull.Value));
        foreach (DataRow row in table.Rows)
        {
            list.Add(new StockTransaction
            {
                StockTxnId = Db.Get<int>(row, "StockTxnId"),
                ProductId = Db.Get<int>(row, "ProductId"),
                ProductName = Db.Get<string?>(row, "ProductName"),
                SKU = Db.Get<string?>(row, "SKU"),
                TxnType = Db.GetString(row, "TxnType"),
                Quantity = Db.Get<int>(row, "Quantity"),
                ReferenceNo = Db.Get<string?>(row, "ReferenceNo"),
                Remarks = Db.Get<string?>(row, "Remarks"),
                TxnDate = Db.Get<DateTime>(row, "TxnDate"),
                UserName = Db.Get<string?>(row, "UserName"),
            });
        }
        return list;
    }
}
