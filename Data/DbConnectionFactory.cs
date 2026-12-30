// ============================================================================
// DbConnectionFactory.cs
// The CONCRETE implementation of IDbConnectionfactory for SQL Server.
// ============================================================================

// WHAT: Imports IDbConnection (the return type).
using System.Data;
// WHAT: Imports SqlConnection from the modern Microsoft.Data.SqlClient NuGet package.
// WHY : Microsoft.Data.SqlClient is the actively maintained SQL Server driver
//       (System.Data.SqlClient is legacy) - good choice.
using Microsoft.Data.SqlClient;

// WHAT: Same namespace as the interface.
namespace backend.Data;

// WHAT: Implements the factory interface. Registered in Program.cs with
//       AddScoped<IDbConnectionfactory, DbConnectionFactory>().
// IMPROVE: Mark it `sealed` (not meant for inheritance) and register it as a Singleton.
public class DbConnectionFactory : IDbConnectionfactory
{
    // WHAT: Holds the app configuration (appsettings.json + secrets.json + env vars ...).
    // IMPROVE: Store only what you need - read the connection string ONCE and keep it in a
    //          `private readonly string _connectionString;` field instead of the whole IConfiguration.
    private readonly IConfiguration _configuration;

    // WHAT: Constructor injection - DI supplies IConfiguration automatically
    //       (it is registered for you by WebApplication.CreateBuilder).
    public DbConnectionFactory(IConfiguration configuration)
    {
        // WHAT: Save the configuration for later use.
        _configuration = configuration;
    }
    // IMPROVE (fail fast): read + validate the connection string in the constructor, or better,
    //   use the Options pattern with startup validation:
    //     builder.Services.AddOptions<DbOptions>().BindConfiguration("ConnectionStrings")
    //            .ValidateDataAnnotations().ValidateOnStart();
    //   Then a missing connection string stops the app at startup instead of at the first request.

    // WHAT: Creates a new SqlConnection each time it is called.
    // WHY : Connections are cheap to create because SqlClient POOLS the real network
    //       connections behind the scenes; you should open late and close early.
    public IDbConnection CreateConnection()
    {
        // WHAT: Reads "ConnectionStrings:DefaultConnection" from configuration
        //       (currently supplied by secrets.json).
        // NOTE: This runs on every call - minor overhead, see IMPROVE above.
        var connectionString = _configuration.GetConnectionString("DefaultConnection");

        // WHAT: Guards against a missing/empty connection string.
        // WHY : Without this you would get a confusing error from SqlConnection later.
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            // WHAT: Throws a clear, descriptive error.
            // WHY : InvalidOperationException = "the app is not in a valid state to do this".
            throw new InvalidOperationException(
                "Database connection string 'DefaultConnection' not found."
            );
        }

        // WHAT: Returns a new (CLOSED) SQL Server connection. The caller opens and disposes it.
        // IMPROVE: Return type DbConnection would allow callers to use OpenAsync().
        return new SqlConnection(connectionString);
    }


}
