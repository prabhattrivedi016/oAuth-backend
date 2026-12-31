// ============================================================================
// DatabaseTestRepository.cs
// Repository dedicated to checking database connectivity.
// UPDATED: now implements IDatabaseTestRepository, is async, is registered in Program.cs,
//          and is the ONLY place with the connection test (the copy in UserRepository was removed).
// ============================================================================

// WHAT: Imports IDbConnectionFactory.
using backend.Data;
// WHAT: Imports the interface we implement.
using backend.Repositories.Interfaces;
// WHAT: Imports Dapper's ExecuteScalarAsync.
using Dapper;

// WHAT: Namespace for repositories.
namespace backend.Repositories;

// WHAT: Implements the contract. Registered as AddScoped<IDatabaseTestRepository, DatabaseTestRepository>().
public sealed class DatabaseTestRepository : IDatabaseTestRepository
{
    // WHAT: Injected connection factory.
    private readonly IDbConnectionFactory _dbConnectionFactory;

    // WHAT: Constructor injection.
    public DatabaseTestRepository(IDbConnectionFactory dbConnectionFactory)
    {
        _dbConnectionFactory = dbConnectionFactory;
    }

    // WHAT: Opens a connection AND runs "SELECT 1".
    // WHY : Opening proves network + login work; running a query also proves the login can
    //       execute commands on the database. Throws on any failure.
    // UPDATED: was synchronous Open() + Console.WriteLine - now async, no console output
    //          (logging is the caller's job, through ILogger).
    public async Task TestConnectionAsync()
    {
        // WHAT: Create the connection; `await using` disposes (closes) it when the method ends.
        await using var connection = _dbConnectionFactory.CreateConnection();

        // WHAT: Explicitly open - so connection errors surface here, clearly.
        await connection.OpenAsync();

        // WHAT: Smallest possible query.
        await connection.ExecuteScalarAsync<int>("SELECT 1");
    }
    // IMPROVE: For production monitoring prefer ASP.NET Core Health Checks
    //          (AddHealthChecks().AddSqlServer(...) + app.MapHealthChecks("/health")).
}
