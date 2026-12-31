// ============================================================================
// UserRepository.cs
// REPOSITORY layer: the only place that should talk to the "Users" data in the DB.
// Currently it only contains a connection test.
// ============================================================================

// WHAT: Imports IDbConnectionFactory.
using backend.Data;
// WHAT: Imports IDbConnection.
using System.Data;
// IMPROVE: Add `using Dapper;` when you write real queries - Dapper (already in backend.csproj)
//          adds extension methods like QueryAsync<T> / ExecuteAsync to IDbConnection.

// WHAT: File-scoped namespace for all repositories.
namespace backend.Repositories;

// WHAT: Concrete repository, injected directly into DatabaseTestController.
// IMPROVE:
//   * Implement the (currently empty) IUserRepository interface:
//       public class UserRepository : IUserRepository
//     and register AddScoped<IUserRepository, UserRepository>() in Program.cs.
//   * Add real data methods, e.g.:
//       public async Task<User?> GetByEmailAsync(string email)
//       {
//           using var conn = _dbConnectionFactory.CreateConnection();
//           return await conn.QuerySingleOrDefaultAsync<User>(
//               "SELECT Id, Email, Name FROM Users WHERE Email = @Email", new { Email = email });
//       }
//     ALWAYS use parameters (@Email), never string concatenation -> prevents SQL injection.
public class UserRepository
{
    // WHAT: The injected connection factory, stored for use in methods.
    private readonly IDbConnectionFactory _dbConnectionFactory;

    // WHAT: Constructor injection of the factory (registered in Program.cs).
    public UserRepository(IDbConnectionFactory dbConnectionFactory)
    {
        // WHAT: Keep a reference to the factory.
        _dbConnectionFactory = dbConnectionFactory;
    }

    // WHAT: Opens a connection to prove the database is reachable.
    // IMPROVE:
    //   * This is an EXACT DUPLICATE of DatabaseTestRepository.TestConnection().
    //     A user repository should not own infrastructure checks - keep it in one place
    //     (DatabaseTestRepository or a Health Check) and delete it here.
    //   * Make it async: public async Task TestConnectionAsync(CancellationToken ct = default)
    //     and `await connection.OpenAsync(ct);` (needs DbConnection instead of IDbConnection).
    public void TestConnection()
    {
        // WHAT: Gets a new connection from the factory. `using` declaration (C# 8) means
        //       Dispose() is called automatically at the end of the method, which CLOSES the
        //       connection and returns it to the pool - even if an exception happens.
        // WHY : Forgetting to dispose connections leaks them and exhausts the pool.
        using IDbConnection connection =
            _dbConnectionFactory.CreateConnection();

        // WHAT: Actually connects to SQL Server (network + login). Throws on failure.
        // IMPROVE: Synchronous - blocks a thread. Prefer OpenAsync.
        connection.Open();

        // WHAT: Prints to the console window.
        // IMPROVE: Use ILogger<UserRepository> (inject it) -> _logger.LogInformation("...").
        //          Console.WriteLine bypasses log levels, structured logging and log sinks.
        //          A repository also shouldn't log success on every call - the caller can.
        Console.WriteLine("DATABASE CONNECTED SUCCESSFULLY!");
    }
}
