// ============================================================================
// IDbConnectionFactory.cs
// The ABSTRACTION (contract) for "something that can create a database connection".
// ============================================================================

// WHAT: Imports IDbConnection - the generic ADO.NET connection interface
//       (implemented by SqlConnection, NpgsqlConnection, MySqlConnection, ...).
// WHY : Returning IDbConnection instead of SqlConnection keeps callers database-agnostic.
using System.Data;

// WHAT: File-scoped namespace for all data-access plumbing.
namespace backend.Data;

// WHAT: Interface with a single method that creates connections.
// WHY : Repositories depend on this interface, not on SqlConnection or IConfiguration directly.
//       That means: the connection string lives in ONE place, and in unit tests you can
//       swap in a fake factory (e.g. an in-memory SQLite connection).
// IMPROVE:
//   * Typo: "IDbConnectionfactory" has a lowercase 'f'. Rename to IDbConnectionFactory
//     (matches the file name and PascalCase convention). Use IDE "Rename" (F2) so all
//     usages in Program.cs, DbConnectionFactory.cs and the repositories update together.
public interface IDbConnectionfactory
{
    // WHAT: Returns a NEW, NOT-YET-OPENED connection. The caller must open and dispose it
    //       (`using var conn = factory.CreateConnection();`).
    // IMPROVE: Return DbConnection (System.Data.Common) instead of IDbConnection - it exposes
    //          OpenAsync(), and Dapper's async methods work best with it. You could also add
    //          a helper: Task<DbConnection> CreateOpenConnectionAsync(CancellationToken ct = default);
    IDbConnection CreateConnection();
}
