using Npgsql;

namespace HelpDesk.Api.Data;

/// <summary>Converts a PostgreSQL URL without interpolating credentials into connection-string syntax.</summary>
public static class DatabaseUrl
{
    public static string? ToNpgsql(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || uri.Scheme is not ("postgres" or "postgresql")
            || string.IsNullOrWhiteSpace(uri.Host)
            || uri.AbsolutePath.Trim('/') is "")
            throw new ArgumentException("DATABASE_URL must be an absolute PostgreSQL URL with a database name.");

        var userInfo = uri.UserInfo.Split(':', 2);
        var connection = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(userInfo[0]),
            SslMode = SslMode.Prefer
        };
        if (userInfo.Length > 1)
            connection.Password = Uri.UnescapeDataString(userInfo[1]);

        foreach (var parameter in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var pair = parameter.Split('=', 2);
            if (!Uri.UnescapeDataString(pair[0]).Equals("sslmode", StringComparison.OrdinalIgnoreCase))
                continue;
            var value = pair.Length > 1 ? Uri.UnescapeDataString(pair[1]).ToLowerInvariant() : "";
            connection.SslMode = value switch
            {
                "disable" => SslMode.Disable,
                "allow" => SslMode.Allow,
                "prefer" => SslMode.Prefer,
                "require" => SslMode.Require,
                "verify-ca" => SslMode.VerifyCA,
                "verify-full" => SslMode.VerifyFull,
                _ => throw new ArgumentException("DATABASE_URL has an unsupported sslmode.")
            };
        }
        return connection.ConnectionString;
    }
}
