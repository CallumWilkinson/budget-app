using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Npgsql;

namespace BudgetLedger.Infrastructure.Users;

/// <summary>
/// Keeps the keys that protect sign-in cookies in PostgreSQL, so that people stay signed in when the app restarts
/// or moves to another machine. ASP.NET Core's interface for this is synchronous. Creating the table needs a lock,
/// because PostgreSQL refuses one of two copies of the app that create it at the same moment.
/// </summary>
/// <param name="dataSource">The application's PostgreSQL connection pool.</param>
internal sealed class PostgresKeyRepository(NpgsqlDataSource dataSource) : IXmlRepository
{
    private const string _createTable = """
        SELECT pg_advisory_xact_lock(hashtextextended('sign_in_keys', 0));
        CREATE TABLE IF NOT EXISTS sign_in_keys (id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, xml text NOT NULL);
        """;

    public IReadOnlyCollection<XElement> GetAllElements()
    {
        using var connection = Open();
        using var command = new NpgsqlCommand("SELECT xml FROM sign_in_keys ORDER BY id", connection);
        using var reader = command.ExecuteReader();
        var keys = new List<XElement>();

        while (reader.Read())
        {
            keys.Add(XElement.Parse(reader.GetString(0)));
        }

        return keys;
    }

    public void StoreElement(XElement element, string friendlyName)
    {
        using var connection = Open();
        using var command = new NpgsqlCommand("INSERT INTO sign_in_keys (xml) VALUES ($1)", connection);
        command.Parameters.Add(new NpgsqlParameter { Value = element.ToString(SaveOptions.DisableFormatting) });
        command.ExecuteNonQuery();
    }

    private NpgsqlConnection Open()
    {
        var connection = dataSource.OpenConnection();
        using var command = new NpgsqlCommand(_createTable, connection);
        command.ExecuteNonQuery();

        return connection;
    }
}
