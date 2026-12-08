using HelpDesk.Api.Data;
using Npgsql;

namespace HelpDesk.Tests.Unit;

public class DatabaseUrlTests
{
    [Fact]
    public void Escaped_credentials_cannot_change_connection_options()
    {
        var result = new NpgsqlConnectionStringBuilder(DatabaseUrl.ToNpgsql(
            "postgresql://demo:p%3Bass%3BSSL%20Mode%3DDisable@example.com/demo%20db?sslmode=verify-full"));
        Assert.Equal("p;ass;SSL Mode=Disable", result.Password);
        Assert.Equal("demo db", result.Database);
        Assert.Equal(SslMode.VerifyFull, result.SslMode);
        Assert.Equal(5432, result.Port);
    }

    [Theory]
    [InlineData("disable", SslMode.Disable)]
    [InlineData("require", SslMode.Require)]
    [InlineData("verify-ca", SslMode.VerifyCA)]
    [InlineData("verify-full", SslMode.VerifyFull)]
    public void Preserves_requested_tls_mode(string mode, SslMode expected)
    {
        var result = new NpgsqlConnectionStringBuilder(DatabaseUrl.ToNpgsql(
            $"postgres://demo:password@example.com:5433/helpdesk?sslmode={mode}"));
        Assert.Equal(expected, result.SslMode);
        Assert.Equal(5433, result.Port);
    }

    [Theory]
    [InlineData("https://example.com/db")]
    [InlineData("postgres://example.com/")]
    [InlineData("postgres://example.com/db?sslmode=invalid")]
    public void Rejects_invalid_configuration_without_echoing_it(string url)
    {
        var error = Assert.Throws<ArgumentException>(() => DatabaseUrl.ToNpgsql(url));
        Assert.DoesNotContain(url, error.Message);
    }

    [Fact]
    public void Missing_url_remains_optional() => Assert.Null(DatabaseUrl.ToNpgsql(null));
}
