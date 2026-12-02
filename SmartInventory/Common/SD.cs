namespace SmartInventory.Common;

/// <summary>Application-wide constants: session keys, roles, loyalty settings.</summary>
public static class SD
{
    // ----- Session keys -------------------------------------------------------
    public const string SessionUserId = "UserId";
    public const string SessionUserName = "UserName";
    public const string SessionFullName = "FullName";
    public const string SessionRole = "Role";
    public const string SessionCart = "BillingCart";

    // ----- Roles --------------------------------------------------------------
    public const string RoleAdmin = "Admin";
    public const string RoleCashier = "Cashier";

    // ----- Stock movement types ----------------------------------------------
    public const string TxnIn = "IN";
    public const string TxnOut = "OUT";
    public const string TxnAdjust = "ADJUST";

    // ----- Payment modes ------------------------------------------------------
    public static readonly string[] PaymentModes = { "Cash", "Card", "UPI", "Credit" };

    /// <summary>Read a shop setting from appsettings.json (AppSettings section).</summary>
    public static T App<T>(string key, T fallback)
    {
        var value = SmartInventory.Common.ConfigAccessor.Current?[$"AppSettings:{key}"];
        if (string.IsNullOrWhiteSpace(value)) return fallback;
        try { return (T)Convert.ChangeType(value, typeof(T)); }
        catch { return fallback; }
    }
}

/// <summary>Static access to IConfiguration so helpers can read shop settings.</summary>
public static class ConfigAccessor
{
    public static IConfiguration? Current;
}
