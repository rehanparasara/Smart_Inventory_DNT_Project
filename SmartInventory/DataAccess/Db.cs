using System.Data;
using Microsoft.Data.SqlClient;

namespace SmartInventory.DataAccess;

/// <summary>
/// Thin ADO.NET helper around SQL Server. Every repository receives this class
/// through dependency injection and calls stored procedures through it.
/// Demonstrates the core ADO.NET objects covered in the course:
/// SqlConnection, SqlCommand, SqlParameter, SqlDataAdapter, DataTable,
/// DataSet, SqlDataReader and ParameterDirection.
/// </summary>
public class Db
{
    private readonly string _connectionString;

    public Db(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' was not found in appsettings.json.");
    }

    /// <summary>Opens and returns a fresh SqlConnection (caller disposes it).</summary>
    public SqlConnection GetConnection()
    {
        var connection = new SqlConnection(_connectionString);
        connection.Open();
        return connection;
    }

    private static SqlCommand CreateCommand(SqlConnection connection, string spName, SqlParameter[] parameters)
    {
        var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;   // safe from SQL injection
        command.CommandText = spName;
        command.CommandTimeout = 30;
        if (parameters.Length > 0) command.Parameters.AddRange(parameters);
        return command;
    }

    /// <summary>Executes a stored procedure that returns no result set.</summary>
    public int ExecuteNonQuery(string spName, params SqlParameter[] parameters)
    {
        using var connection = GetConnection();
        using var command = CreateCommand(connection, spName, parameters);
        return command.ExecuteNonQuery();
    }

    /// <summary>Executes a stored procedure returning a single scalar value.</summary>
    public object? ExecuteScalar(string spName, params SqlParameter[] parameters)
    {
        using var connection = GetConnection();
        using var command = CreateCommand(connection, spName, parameters);
        return command.ExecuteScalar();
    }

    /// <summary>Fills a disconnected DataTable using SqlDataAdapter.</summary>
    public DataTable ExecuteDataTable(string spName, params SqlParameter[] parameters)
    {
        using var connection = GetConnection();
        using var command = CreateCommand(connection, spName, parameters);
        using var adapter = new SqlDataAdapter(command);
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }

    /// <summary>Fills a DataSet when the stored procedure returns multiple result sets.</summary>
    public DataSet ExecuteDataSet(string spName, params SqlParameter[] parameters)
    {
        using var connection = GetConnection();
        using var command = CreateCommand(connection, spName, parameters);
        using var adapter = new SqlDataAdapter(command);
        var dataSet = new DataSet();
        adapter.Fill(dataSet);
        return dataSet;
    }

    // --------------------------------------------------------------------------
    //  Safe row->property converters (they also handle DBNull values)
    // --------------------------------------------------------------------------

    public static T Get<T>(DataRow row, string column)
    {
        var value = row.Table.Columns.Contains(column) ? row[column] : DBNull.Value;
        if (value is null || value == DBNull.Value) return default!;
        var targetType = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
        return (T)Convert.ChangeType(value, targetType);
    }

    public static string GetString(DataRow row, string column)
    {
        var value = row.Table.Columns.Contains(column) ? row[column] : DBNull.Value;
        return value == DBNull.Value ? string.Empty : Convert.ToString(value) ?? string.Empty;
    }
}
