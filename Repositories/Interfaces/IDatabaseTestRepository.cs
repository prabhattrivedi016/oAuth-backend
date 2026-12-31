// ============================================================================
// IDatabaseTestRepository.cs  (NEW)
// CONTRACT for the database connectivity check used by DatabaseTestController.
// ============================================================================

// WHAT: Namespace for repository interfaces.
namespace backend.Repositories.Interfaces;

// WHAT: One method: verify the database is reachable.
public interface IDatabaseTestRepository
{
    // WHAT: Completes normally when the DB is reachable; throws (e.g. SqlException) when not.
    Task TestConnectionAsync();
}
