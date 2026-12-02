using System.Data;
using Microsoft.Data.SqlClient;
using SmartInventory.Common;
using SmartInventory.DataAccess;
using SmartInventory.Models;

namespace SmartInventory.Repositories;

public class UserRepository
{
    private readonly Db _db;
    public UserRepository(Db db) => _db = db;

    /// <summary>Fetch one user by username (used by the login screen).</summary>
    public User? GetByUsername(string username)
    {
        var table = _db.ExecuteDataTable("usp_User_GetByUsername",
            new SqlParameter("@Username", username.Trim()));
        return table.Rows.Count == 0 ? null : Map(table.Rows[0]);
    }

    public List<User> GetAll()
    {
        var users = new List<User>();
        foreach (DataRow row in _db.ExecuteDataTable("usp_User_GetAll").Rows)
            users.Add(Map(row));
        return users;
    }

    /// <summary>Create a new user with a freshly generated salt + PBKDF2 hash.</summary>
    public void Create(User user, string plainPassword)
    {
        var salt = SecurityHelper.GenerateSalt();
        var hash = SecurityHelper.HashPassword(plainPassword, salt);
        _db.ExecuteNonQuery("usp_User_Create",
            new SqlParameter("@Username", user.Username.Trim()),
            new SqlParameter("@PasswordHash", hash),
            new SqlParameter("@Salt", salt),
            new SqlParameter("@FullName", user.FullName),
            new SqlParameter("@Email", (object?)user.Email ?? DBNull.Value),
            new SqlParameter("@Role", user.Role));
    }

    public void ToggleActive(int userId, bool isActive)
    {
        _db.ExecuteNonQuery("usp_User_ToggleActive",
            new SqlParameter("@UserId", userId),
            new SqlParameter("@IsActive", isActive));
    }

    private static User Map(DataRow row) => new()
    {
        UserId = Db.Get<int>(row, "UserId"),
        Username = Db.GetString(row, "Username"),
        FullName = Db.GetString(row, "FullName"),
        Email = Db.Get<string?>(row, "Email"),
        Role = Db.GetString(row, "Role"),
        IsActive = Db.Get<bool>(row, "IsActive"),
        CreatedOn = Db.Get<DateTime>(row, "CreatedOn"),
        PasswordHash = Db.GetString(row, "PasswordHash"),
        Salt = Db.GetString(row, "Salt"),
    };
}
