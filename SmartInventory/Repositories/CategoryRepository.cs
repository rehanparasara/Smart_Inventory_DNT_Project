using System.Data;
using Microsoft.Data.SqlClient;
using SmartInventory.DataAccess;
using SmartInventory.Models;

namespace SmartInventory.Repositories;

public class CategoryRepository
{
    private readonly Db _db;
    public CategoryRepository(Db db) => _db = db;

    public List<Category> GetAll()
    {
        var list = new List<Category>();
        foreach (DataRow row in _db.ExecuteDataTable("usp_Category_GetAll").Rows)
        {
            list.Add(new Category
            {
                CategoryId = Db.Get<int>(row, "CategoryId"),
                Name = Db.GetString(row, "Name"),
                Description = Db.Get<string?>(row, "Description"),
                ProductCount = Db.Get<int>(row, "ProductCount"),
            });
        }
        return list;
    }

    public Category? GetById(int categoryId)
    {
        var table = _db.ExecuteDataTable("usp_Category_GetById",
            new SqlParameter("@CategoryId", categoryId));
        if (table.Rows.Count == 0) return null;
        var row = table.Rows[0];
        return new Category
        {
            CategoryId = Db.Get<int>(row, "CategoryId"),
            Name = Db.GetString(row, "Name"),
            Description = Db.Get<string?>(row, "Description"),
        };
    }

    /// <summary>Insert (CategoryId = 0) or update through one stored procedure.</summary>
    public void Save(Category category)
    {
        var idParam = new SqlParameter("@CategoryId", System.Data.SqlDbType.Int)
        {
            Value = category.CategoryId,
            Direction = ParameterDirection.InputOutput
        };
        _db.ExecuteNonQuery("usp_Category_Save",
            idParam,
            new SqlParameter("@Name", category.Name),
            new SqlParameter("@Description", (object?)category.Description ?? DBNull.Value));
        category.CategoryId = (int)idParam.Value!;
    }

    /// <summary>Returns false when the category is still referenced by products.</summary>
    public bool Delete(int categoryId)
    {
        try
        {
            _db.ExecuteNonQuery("usp_Category_Delete", new SqlParameter("@CategoryId", categoryId));
            return true;
        }
        catch (SqlException)
        {
            return false;   // SP raised an error: category in use
        }
    }
}
