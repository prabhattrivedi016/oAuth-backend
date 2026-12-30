// ============================================================================
// DatabaseTestRepository.cs
// Repository dedicated to checking database connectivity.
// NOTE: This class is currently UNUSED - it is not registered in Program.cs and no
//       controller injects it. DatabaseTestController uses UserRepository instead.
// ============================================================================

// WHAT: Imports IDbConnectionfactory.
using backend.Data;
// WHAT: Imports IDbConnection.
using System.Data;

// WHAT: File-scoped namespace for repositories.
namespace backend.Repositories;

// WHAT: Concrete class with one diagnostic method.
// IMPROVE (pick one):
//   A) Use it: register `builder.Services.AddScoped<DatabaseTestRepository>();` in Program.cs,
//      inject it into DatabaseTestController, and remove TestConnection() from UserRepository.
//   B) Replace it with ASP.NET Core Health Checks (AddHealthChecks().AddSqlServer(...)) and delete
//      this file - the built-in approach integrates with load balancers / Kubernetes / monitoring.
public class DatabaseTestRepository
{
    // WHAT: Injected connection factory.
    private readonly IDbConnectionfactory _dbConnectionFactory;

    // WHAT: Constructor injection.
    public DatabaseTestRepository(IDbConnectionfactory dbConnectionFactory)
    {
        // WHAT: Store the factory.
        _dbConnectionFactory = dbConnectionFactory;
    }

    // WHAT: Opens and closes a connection to verify the DB is reachable. Throws if not.
    // IMPROVE: Make it async and actually run a trivial query, e.g.
    //            await conn.ExecuteScalarAsync<int>("SELECT 1");
    //          which proves the login can execute commands, not just connect.
    public void TestConnection()
    {
        // WHAT: Create a connection; `using` disposes (closes) it when the method ends.
        using IDbConnection connection =
            _dbConnectionFactory.CreateConnection();

        // WHAT: Opens the connection (network + authentication). Throws on failure.
        // IMPROVE: Use OpenAsync to avoid blocking a thread-pool thread.
        connection.Open();

        // WHAT: Writes to the console.
        // IMPROVE: Replace with an injected ILogger<DatabaseTestRepository>.
        Console.WriteLine("DATABASE CONNECTED SUCCESSFULLY!");
    }
}
