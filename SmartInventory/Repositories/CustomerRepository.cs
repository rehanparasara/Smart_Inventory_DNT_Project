using System.Data;
using Microsoft.Data.SqlClient;
using SmartInventory.DataAccess;
using SmartInventory.Models;

namespace SmartInventory.Repositories;

public class CustomerRepository
{
    private readonly Db _db;
    public CustomerRepository(Db db) => _db = db;

    public List<Customer> Search(string? searchTerm)
    {
        var list = new List<Customer>();
        var table = _db.ExecuteDataTable("usp_Customer_Search",
            new SqlParameter("@Search", (object?)searchTerm ?? DBNull.Value));
        foreach (DataRow row in table.Rows)
        {
            list.Add(new Customer
            {
                CustomerId = Db.Get<int>(row, "CustomerId"),
                Name = Db.GetString(row, "Name"),
                Phone = Db.GetString(row, "Phone"),
                Email = Db.Get<string?>(row, "Email"),
                Address = Db.Get<string?>(row, "Address"),
                LoyaltyPoints = Db.Get<int>(row, "LoyaltyPoints"),
                CreatedOn = Db.Get<DateTime>(row, "CreatedOn"),
            });
        }
        return list;
    }

    public Customer? GetById(int customerId)
    {
        var table = _db.ExecuteDataTable("usp_Customer_GetById",
            new SqlParameter("@CustomerId", customerId));
        if (table.Rows.Count == 0) return null;
        var row = table.Rows[0];
        return new Customer
        {
            CustomerId = Db.Get<int>(row, "CustomerId"),
            Name = Db.GetString(row, "Name"),
            Phone = Db.GetString(row, "Phone"),
            Email = Db.Get<string?>(row, "Email"),
            Address = Db.Get<string?>(row, "Address"),
            LoyaltyPoints = Db.Get<int>(row, "LoyaltyPoints"),
            CreatedOn = Db.Get<DateTime>(row, "CreatedOn"),
        };
    }

    public void Save(Customer customer)
    {
        var idParam = new SqlParameter("@CustomerId", SqlDbType.Int)
        {
            Value = customer.CustomerId,
            Direction = ParameterDirection.InputOutput
        };
        _db.ExecuteNonQuery("usp_Customer_Save",
            idParam,
            new SqlParameter("@Name", customer.Name),
            new SqlParameter("@Phone", customer.Phone),
            new SqlParameter("@Email", (object?)customer.Email ?? DBNull.Value),
            new SqlParameter("@Address", (object?)customer.Address ?? DBNull.Value));
        customer.CustomerId = (int)idParam.Value!;
    }

    public bool Delete(int customerId)
    {
        try
        {
            _db.ExecuteNonQuery("usp_Customer_Delete",
                new SqlParameter("@CustomerId", customerId));
            return true;
        }
        catch (SqlException)
        {
            return false;   // customer already has invoices
        }
    }
}
