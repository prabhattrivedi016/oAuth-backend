// ============================================================================
// HomeRepository.cs
// REPOSITORY layer for Home: the ONLY layer that talks to SQL Server.
// No HTTP concepts here (no IActionResult, no status codes) and no business rules -
// just "call the stored procedure, map the rows, return them".
// ============================================================================
//
// ABOUT CANCELLATION TOKENS (deliberately NOT used in this project for now)
// ---------------------------------------------------------------------------
// A CancellationToken is a "stop signal". ASP.NET Core gives every request one that fires
// when the client disconnects (browser tab closed, user navigates away, frontend aborts fetch,
// HTTP timeout). If you pass it all the way down to Dapper, SQL Server cancels the query too.
//
// WITH a token:
//   + Stops wasted work: abandoned requests stop using DB CPU, I/O, locks and a pooled connection.
//   + Under heavy load / slow queries / users spamming refresh, this keeps the server healthy.
//   + Graceful shutdown can abort long-running work.
//   - Every method signature gets an extra parameter that must be passed through every layer.
//   - Cancellation surfaces as OperationCanceledException, which you then should handle
//     (otherwise it is logged as a 500 error even though nobody is waiting for the answer).
//   - For WRITE operations you must think about it: cancelling halfway through several
//     statements without a transaction can leave partial data.
//
// WITHOUT a token (current choice):
//   + Simpler code - easier to read and learn; fewer parameters.
//   + A started query always runs to completion - predictable, no partial-cancel surprises.
//   - If the client leaves, the query still finishes and the result is thrown away.
//     For a tiny, fast query like this pickList SP the cost is negligible.
//
// RULE OF THUMB: fine to skip for small/fast queries; add it for slow reports, searches,
// exports, or any endpoint that may be called very frequently. Adding it later is mechanical:
//   add `CancellationToken cancellationToken` to the controller action (ASP.NET fills it),
//   pass it through service -> repository, and into `new CommandDefinition(..., cancellationToken: ...)`.
// ============================================================================

// WHAT: Imports IDbConnectionFactory (to create connections).
using backend.Data;
// WHAT: Imports PickListDto (row type).
using backend.Dtos;
// WHAT: Imports IHomeRepository (the contract we implement).
using backend.Repositories.Interfaces;
// WHAT: Imports Dapper extension methods (QueryAsync, ExecuteAsync, ...) on DbConnection.
using Dapper;
// WHAT: Imports CommandType and DbType enums.
using System.Data;

// WHAT: Namespace for repository implementations.
namespace backend.Repositories;

// WHAT: Implements IHomeRepository. Registered in Program.cs as
//       AddScoped<IHomeRepository, HomeRepository>().
public sealed class HomeRepository : IHomeRepository
{
    // WHAT: Stored procedure name kept in a constant.
    // WHY : One place to change it; avoids typos when the same SP is used in several methods.
    //       Brackets + schema ([dbo].[...]) avoid ambiguity and a schema lookup on the server.
    private const string GetPickListMasterSp = "[dbo].[usp_Get_Picklist_Master]";

    // WHAT: Injected connection factory.
    private readonly IDbConnectionFactory _dbConnectionFactory;

    // WHAT: Constructor injection (factory registered as Singleton in Program.cs).
    public HomeRepository(IDbConnectionFactory dbConnectionFactory)
    {
        _dbConnectionFactory = dbConnectionFactory;
    }

    // WHAT: Runs   EXEC [dbo].[usp_Get_Picklist_Master] @fieldName = '<fieldName>'
    //       and returns every row as a PickListDto.
    public async Task<IReadOnlyList<PickListDto>> GetPickListAsync(string fieldName)
    {
        // WHAT: Create a connection. `await using` disposes it asynchronously at the end of the
        //       method -> the connection goes back to the pool even if an exception is thrown.
        // WHY : No explicit OpenAsync() needed - Dapper opens a closed connection and closes it after.
        await using var connection = _dbConnectionFactory.CreateConnection();

        // WHAT: SQL parameters container.
        var parameters = new DynamicParameters();

        // WHAT: Adds @fieldName as a typed parameter.
        //   DbType.String = NVARCHAR, size 100 = matches the SP parameter nvarchar(100).
        // WHY : - PARAMETERS (never string concatenation) prevent SQL injection.
        //       - Matching type + size lets SQL Server reuse one cached execution plan.
        parameters.Add("@fieldName", fieldName, DbType.String, size: 100);

        // WHAT: Executes the SP and maps each row to PickListDto (columns id/name/value -> Id/Name/Value).
        //   commandType: StoredProcedure -> sent as an RPC call (no "EXEC ..." string building).
        var rows = await connection.QueryAsync<PickListDto>(
            GetPickListMasterSp,
            parameters,
            commandType: CommandType.StoredProcedure);

        // WHAT: Convert to a List (QueryAsync is already buffered; AsList() avoids an extra copy).
        return rows.AsList();
    }

    // IMPROVE (future CRUD): follow the same pattern -
    //   Insert/Update/Delete -> connection.ExecuteAsync(sp, parameters, commandType: ...)   (rows affected)
    //   Insert returning id  -> connection.ExecuteScalarAsync<int>(...)
    //   Single row           -> connection.QuerySingleOrDefaultAsync<T>(...)
    //   Multiple result sets -> connection.QueryMultipleAsync(...)
    //   Several writes that must all succeed -> open the connection and use a transaction:
    //       await connection.OpenAsync(); await using var tx = await connection.BeginTransactionAsync();
    //       ... pass `transaction: tx` to each call ... await tx.CommitAsync();
}
