using System.Text.Json;

namespace SmartInventory.Common;

/// <summary>Store complex objects (like the billing cart) in the session as JSON.</summary>
public static class SessionExtensions
{
    public static void SetObjectAsJson<T>(this ISession session, string key, T value)
        => session.SetString(key, JsonSerializer.Serialize(value));

    public static T? GetObjectFromJson<T>(this ISession session, string key)
    {
        var json = session.GetString(key);
        return string.IsNullOrWhiteSpace(json) ? default : JsonSerializer.Deserialize<T>(json);
    }
}
