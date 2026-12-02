using System.Data;
using Microsoft.Data.SqlClient;
using SmartInventory.DataAccess;
using SmartInventory.Models;

namespace SmartInventory.Repositories;

public class ProductRepository
{
    private readonly Db _db;
    public ProductRepository(Db db) => _db = db;

    /// <summary>Search by name/SKU with an optional category filter.</summary>
    public List<Product> Search(string? searchTerm, int categoryId = 0)
    {
        var list = new List<Product>();
        var table = _db.ExecuteDataTable("usp_Product_Search",
            new SqlParameter("@Search", (object?)searchTerm ?? DBNull.Value),
            new SqlParameter("@CategoryId", categoryId));
        foreach (DataRow row in table.Rows)
            list.Add(Map(row));
        return list;
    }

    public List<Product> GetLowStock()
    {
        var list = new List<Product>();
        foreach (DataRow row in _db.ExecuteDataTable("usp_Product_LowStock").Rows)
            list.Add(Map(row));
        return list;
    }

    public Product? GetById(int productId)
    {
        var table = _db.ExecuteDataTable("usp_Product_GetById",
            new SqlParameter("@ProductId", productId));
        return table.Rows.Count == 0 ? null : Map(table.Rows[0]);
    }

    /// <summary>
    /// Demonstrates the CONNECTED side of ADO.NET: SqlDataReader with
    /// ExecuteReader + HasRows, used for the fast SKU lookup in billing.
    /// </summary>
    public Product? GetBySku(string sku)
    {
        using var connection = _db.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "usp_Product_GetBySku";
        command.Parameters.AddWithValue("@SKU", sku.Trim());

        using var reader = command.ExecuteReader();
        if (!reader.HasRows) return null;
        reader.Read();
        return new Product
        {
            ProductId = reader.GetInt32(reader.GetOrdinal("ProductId")),
            SKU = reader.GetString(reader.GetOrdinal("SKU")),
            Name = reader.GetString(reader.GetOrdinal("Name")),
            Unit = reader.GetString(reader.GetOrdinal("Unit")),
            SellingPrice = reader.GetDecimal(reader.GetOrdinal("SellingPrice")),
            GSTPercentage = reader.GetDecimal(reader.GetOrdinal("GSTPercentage")),
            StockQty = reader.GetInt32(reader.GetOrdinal("StockQty")),
        };
    }

    /// <summary>
    /// Insert (ProductId = 0, with opening stock) or update product master data.
    /// Stock corrections always go through the Stock module to keep an audit trail.
    /// </summary>
    public void Save(Product product, int openingStock, int userId)
    {
        var idParam = new SqlParameter("@ProductId", SqlDbType.Int)
        {
            Value = product.ProductId,
            Direction = ParameterDirection.InputOutput
        };
        _db.ExecuteNonQuery("usp_Product_Save",
            idParam,
            new SqlParameter("@SKU", product.SKU.Trim()),
            new SqlParameter("@Name", product.Name),
            new SqlParameter("@CategoryId", product.CategoryId),
            new SqlParameter("@SupplierId", (object?)product.SupplierId ?? DBNull.Value),
            new SqlParameter("@CostPrice", product.CostPrice),
            new SqlParameter("@SellingPrice", product.SellingPrice),
            new SqlParameter("@GSTPercentage", product.GSTPercentage),
            new SqlParameter("@ReorderLevel", product.ReorderLevel),
            new SqlParameter("@Unit", product.Unit),
            new SqlParameter("@IsActive", product.IsActive),
            new SqlParameter("@OpeningStock", openingStock),
            new SqlParameter("@UserId", userId));
        product.ProductId = (int)idParam.Value!;
    }

    public bool SoftDelete(int productId)
    {
        try
        {
            _db.ExecuteNonQuery("usp_Product_SoftDelete",
                new SqlParameter("@ProductId", productId));
            return true;
        }
        catch (SqlException)
        {
            return false;
        }
    }

    private static Product Map(DataRow row) => new()
    {
        ProductId = Db.Get<int>(row, "ProductId"),
        SKU = Db.GetString(row, "SKU"),
        Name = Db.GetString(row, "Name"),
        CategoryId = Db.Get<int>(row, "CategoryId"),
        CategoryName = Db.GetString(row, "CategoryName"),
        SupplierId = Db.Get<int?>(row, "SupplierId"),
        SupplierName = Db.Get<string?>(row, "SupplierName"),
        CostPrice = Db.Get<decimal>(row, "CostPrice"),
        SellingPrice = Db.Get<decimal>(row, "SellingPrice"),
        GSTPercentage = Db.Get<decimal>(row, "GSTPercentage"),
        StockQty = Db.Get<int>(row, "StockQty"),
        ReorderLevel = Db.Get<int>(row, "ReorderLevel"),
        Unit = Db.GetString(row, "Unit"),
        IsActive = Db.Get<bool>(row, "IsActive"),
        CreatedOn = Db.Get<DateTime>(row, "CreatedOn"),
    };
}
