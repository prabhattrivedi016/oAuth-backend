// ============================================================================
// IDbConnectionFactory.cs
// The ABSTRACTION (contract) for "something that can create a database connection".
// Every repository depends on this interface - never on SqlConnection directly.
// ============================================================================

// WHAT: Imports DbConnection - the abstract base class of every ADO.NET connection
//       (SqlConnection, NpgsqlConnection, MySqlConnection ...).
// WHY : Unlike the older IDbConnection interface, DbConnection has OpenAsync(), DisposeAsync()
//       and works best with Dapper's async methods (QueryAsync, ExecuteAsync ...).
using System.Data.Common;

// WHAT: File-scoped namespace (C# 10) for all data-access plumbing.
namespace backend.Data;

// WHAT: Interface with a single method that creates connections.
// WHY : - The connection string lives in ONE place (the implementation).
//       - In unit tests you can swap in a fake factory.
// UPDATED: renamed from "IDbConnectionfactory" (lowercase f) to IDbConnectionFactory -
//          .NET names use PascalCase: every word starts with a capital letter.
public interface IDbConnectionFactory
{
    // WHAT: Returns a NEW, NOT-YET-OPENED connection.
    // WHY : The caller decides when to open it and MUST dispose it:
    //         await using var connection = _dbConnectionFactory.CreateConnection();
    //       Dapper opens a closed connection automatically and closes it again after the query.
    // UPDATED: return type changed from IDbConnection to DbConnection (async support).
    DbConnection CreateConnection();
}
