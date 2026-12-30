// ============================================================================
// DatabaseTestController.cs
// A small diagnostic API endpoint: GET /api/DatabaseTest/TestConnection
// tells you whether the app can open a connection to SQL Server.
// ============================================================================

// WHAT: Imports UserRepository (the class this controller uses).
using backend.Repositories;
// WHAT: Imports ControllerBase, IActionResult, [ApiController], [Route], [HttpGet], Ok(), StatusCode().
using Microsoft.AspNetCore.Mvc;

// WHAT: File-scoped namespace (C# 10) - everything in this file belongs to backend.Controllers.
// WHY : Saves one level of indentation compared to `namespace x { ... }`.
namespace backend.Controllers;

// WHAT: Marks this class as an API controller. Enables automatic 400 responses for invalid
//       models, binding-source inference ([FromBody] etc.) and requires attribute routing.
[ApiController]
// WHAT: Base URL for this controller. [controller] is replaced by the class name minus
//       "Controller" -> "api/DatabaseTest".
// IMPROVE: Use lowercase/kebab routes for consistency, e.g. [Route("api/database-test")].
[Route("api/[controller]")]
// WHAT: ControllerBase = controller WITHOUT view support (perfect for JSON APIs).
//       (Controller, without "Base", adds Razor view features you don't need.)
public class DatabaseTestController : ControllerBase
{
    // WHAT: Field that holds the injected repository. `readonly` = only set in constructor.
    // WHY : Underscore prefix is the common .NET convention for private fields.
    // IMPROVE:
    //   * This controller is about DB *testing*, yet it uses UserRepository.TestConnection().
    //     DatabaseTestRepository has the exact same method and is the natural fit -
    //     use it (and register it in Program.cs), and remove TestConnection from UserRepository.
    //   * Depend on an interface (IUserRepository / IDatabaseTestRepository) instead of
    //     a concrete class so it can be mocked in unit tests.
    private readonly UserRepository _userRepository;

    // WHAT: Constructor injection - ASP.NET Core's DI container creates the controller and
    //       passes in a UserRepository (registered with AddScoped in Program.cs).
    // WHY : The controller does not create its own dependencies -> loose coupling, testable.
    // IMPROVE: C# 12 primary constructor shortens this:
    //          public class DatabaseTestController(UserRepository userRepository) : ControllerBase
    public DatabaseTestController(UserRepository userRepository)
    {
        // WHAT: Stores the injected instance for use in action methods.
        _userRepository = userRepository;
    }

    // WHAT: This action handles HTTP GET at /api/DatabaseTest/TestConnection.
    // IMPROVE:
    //   * Add [ProducesResponseType(200)] / [ProducesResponseType(500)] so Swagger documents responses.
    //   * For real-world monitoring use built-in Health Checks instead of a custom endpoint:
    //       builder.Services.AddHealthChecks().AddSqlServer(connStr);  app.MapHealthChecks("/health");
    //   * Protect or remove this endpoint in production - it reveals infrastructure details.
    [HttpGet("TestConnection")]
    // WHAT: IActionResult lets the method return different HTTP status codes (200, 500 ...).
    // IMPROVE: Make it async -> `public async Task<IActionResult> TestConnection()` and await
    //          an async repository method, so the request thread is not blocked while
    //          waiting on the network/database.
    public IActionResult TestConnection()
    {
        // WHAT: try/catch so a failed connection becomes a clean JSON 500 instead of a crash page.
        try
        {
            // WHAT: Opens (and closes) a DB connection. Throws if the server is unreachable,
            //       the credentials are wrong, or the connection string is missing.
            _userRepository.TestConnection();

            // WHAT: Returns HTTP 200 with an anonymous object serialized to JSON:
            //       { "success": true, "message": "DATABASE CONNECTED SUCCESSFULLY!" }
            // IMPROVE: Use a typed response class/record (e.g. ApiResponse<T>) so every endpoint
            //          returns the same shape and Swagger can show the schema.
            return Ok(new
            {
                success = true,
                message = "DATABASE CONNECTED SUCCESSFULLY!"
            });
        }
        // WHAT: Catches ANY exception thrown above.
        // IMPROVE: Catch the specific SqlException / InvalidOperationException, and LOG it
        //          (inject ILogger<DatabaseTestController> and call _logger.LogError(ex, "...")).
        //          Right now the error is lost from the server logs.
        catch (Exception ex)
        {
            // WHAT: Returns HTTP 500 with a JSON error body.
            // IMPROVE (security): `ex.Message` is sent to the client - SQL errors can reveal
            //   server names, database names or user names. Return a generic message (or
            //   Problem(...) / ProblemDetails) and keep the details in the logs only.
            return StatusCode(500, new
            {
                success = false,
                message = "DATABASE CONNECTION FAILED!",
                error = ex.Message
            });
        }
    }
}
