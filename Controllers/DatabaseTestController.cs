// ============================================================================
// DatabaseTestController.cs
// Diagnostic endpoint:  GET /api/DatabaseTest/TestConnection
// Tells you whether the app can reach SQL Server.
// UPDATED:
//   - uses IDatabaseTestRepository (was UserRepository - wrong responsibility)
//   - async
//   - returns the standard ApiResponseDto envelope
//   - no try/catch / no ex.Message leak: failures go to GlobalExceptionHandler (and are logged)
// NOTE: It calls the repository directly (no service) because there is no business logic in a
//       connectivity check. Real features should go Controller -> Service -> Repository.
// ============================================================================

// WHAT: Imports ApiResponseDto.
using backend.Dtos;
// WHAT: Imports IDatabaseTestRepository.
using backend.Repositories.Interfaces;
// WHAT: Imports MVC types.
using Microsoft.AspNetCore.Mvc;

// WHAT: File-scoped namespace.
namespace backend.Controllers;

// WHAT: API controller with automatic validation behaviour.
[ApiController]
// WHAT: Base route "api/DatabaseTest".
[Route("api/[controller]")]
// WHAT: Responses are JSON.
[Produces("application/json")]
public class DatabaseTestController : ControllerBase
{
    // WHAT: Injected repository (interface -> mockable in tests).
    private readonly IDatabaseTestRepository _databaseTestRepository;

    // WHAT: Constructor injection.
    public DatabaseTestController(IDatabaseTestRepository databaseTestRepository)
    {
        _databaseTestRepository = databaseTestRepository;
    }

    // WHAT: GET /api/DatabaseTest/TestConnection
    [HttpGet("TestConnection")]
    public async Task<ActionResult<ApiResponseDto<object>>> TestConnection()
    {
        // WHAT: Throws if the DB is unreachable -> GlobalExceptionHandler handles the error.
        await _databaseTestRepository.TestConnectionAsync();

        // WHAT: Return success in the standard ApiResponseDto format.
        return Ok(ApiResponseDto<object>.Ok(null, "DATABASE CONNECTED SUCCESSFULLY!"));
    }
    // IMPROVE: Restrict or remove this endpoint in production (it reveals infrastructure state).
}
