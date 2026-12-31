// ============================================================================
// DbConnectionFactory.cs
// The CONCRETE implementation of IDbConnectionFactory for SQL Server.
// Registered in Program.cs as a SINGLETON (one instance for the whole app).
// ============================================================================

// WHAT: Imports DbConnection (the return type).
using System.Data.Common;
// WHAT: Imports SqlConnection from the modern, maintained SQL Server driver package.
using Microsoft.Data.SqlClient;

// WHAT: Same namespace as the interface.
namespace backend.Data;

// WHAT: `sealed` = no class may inherit from this one.
// WHY : It is not designed for inheritance; sealed also lets the JIT optimise calls slightly.
public sealed class DbConnectionFactory : IDbConnectionFactory
{
    // WHAT: The connection string, read ONCE when the factory is created.
    // WHY : Before, the whole IConfiguration was stored and the string was re-read on every call.
    //       Storing only what we need is simpler and faster.
    private readonly string _connectionString;

    // WHAT: Constructor injection - DI passes IConfiguration (registered automatically by
    //       WebApplication.CreateBuilder; it merges appsettings.json, secrets.json, env vars ...).
    public DbConnectionFactory(IConfiguration configuration)
    {
        // WHAT: Reads "ConnectionStrings:DefaultConnection" (supplied by secrets.json locally).
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        // WHAT: Fail fast if the connection string is missing or blank.
        // WHY : A clear error message beats a confusing SqlClient error later.
        // NOTE: Because the factory is a Singleton created on first use, this throws on the first
        //       request that needs the database.
        // IMPROVE: Use the Options pattern with .ValidateOnStart() to fail at app startup instead.
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            // WHAT: InvalidOperationException = "the app is not configured correctly for this".
            throw new InvalidOperationException(
                "Database connection string 'DefaultConnection' not found."
            );
        }

        // WHAT: Keep the validated value for CreateConnection().
        _connectionString = connectionString;
    }

    // WHAT: Creates a new (closed) SqlConnection every time it is called.
    // WHY : Creating connection OBJECTS is cheap - SqlClient keeps a POOL of real network
    //       connections behind the scenes. Rule: open late, dispose early.
    public DbConnection CreateConnection() => new SqlConnection(_connectionString);
}
