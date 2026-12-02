using System.Data;
using System.Data.SqlTypes;
using Microsoft.Data.SqlClient;
using SmartInventory.DataAccess;
using SmartInventory.Models;

namespace SmartInventory.Repositories;

public class SupplierRepository
{
    private readonly Db _db;
    public SupplierRepository(Db db) => _db = db;

    public List<Supplier> GetAll()
    {
        var list = new List<Supplier>();
        foreach (DataRow row in _db.ExecuteDataTable("usp_Supplier_GetAll").Rows)
        {
            list.Add(new Supplier
            {
                SupplierId = Db.Get<int>(row, "SupplierId"),
                Name = Db.GetString(row, "Name"),
                ContactPerson = Db.Get<string?>(row, "ContactPerson"),
                Phone = Db.Get<string?>(row, "Phone"),
                Email = Db.Get<string?>(row, "Email"),
                Address = Db.Get<string?>(row, "Address"),
                GSTIN = Db.Get<string?>(row, "GSTIN"),
            });
        }
        return list;
    }

    public Supplier? GetById(int supplierId)
    {
        var table = _db.ExecuteDataTable("usp_Supplier_GetById",
            new SqlParameter("@SupplierId", supplierId));
        if (table.Rows.Count == 0) return null;
        var row = table.Rows[0];
        return new Supplier
        {
            SupplierId = Db.Get<int>(row, "SupplierId"),
            Name = Db.GetString(row, "Name"),
            ContactPerson = Db.Get<string?>(row, "ContactPerson"),
            Phone = Db.Get<string?>(row, "Phone"),
            Email = Db.Get<string?>(row, "Email"),
            Address = Db.Get<string?>(row, "Address"),
            GSTIN = Db.Get<string?>(row, "GSTIN"),
        };
    }

    public void Save(Supplier supplier)
    {
        var idParam = new SqlParameter("@SupplierId", SqlDbType.Int)
        {
            Value = supplier.SupplierId,
            Direction = ParameterDirection.InputOutput
        };
        _db.ExecuteNonQuery("usp_Supplier_Save",
            idParam,
            new SqlParameter("@Name", supplier.Name),
            new SqlParameter("@ContactPerson", (object?)supplier.ContactPerson ?? DBNull.Value),
            new SqlParameter("@Phone", (object?)supplier.Phone ?? DBNull.Value),
            new SqlParameter("@Email", (object?)supplier.Email ?? DBNull.Value),
            new SqlParameter("@Address", (object?)supplier.Address ?? DBNull.Value),
            new SqlParameter("@GSTIN", (object?)supplier.GSTIN ?? DBNull.Value));
        supplier.SupplierId = (int)idParam.Value!;
    }

    public bool Delete(int supplierId)
    {
        try
        {
            _db.ExecuteNonQuery("usp_Supplier_Delete", new SqlParameter("@SupplierId", supplierId));
            return true;
        }
        catch (SqlException)
        {
            return false;
        }
    }
}
