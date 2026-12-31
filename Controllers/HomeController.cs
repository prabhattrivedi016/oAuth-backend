// ============================================================================
// HomeController.cs
// CONTROLLER (HTTP) layer for Home endpoints.
// Responsibilities ONLY: read the request, validate input, call the service,
// wrap the result in ApiResponseDto and pick the HTTP status code.
// No SQL here, no business rules here, no try/catch here (GlobalExceptionHandler does that).
//
// Endpoint:  GET /api/Home/getPickList?fieldName=userType
// Calls   :  HomeController -> IHomeService -> IHomeRepository -> [dbo].[usp_Get_Picklist_Master]
// ============================================================================

// WHAT: Imports [Required] / [StringLength] validation attributes.
using System.ComponentModel.DataAnnotations;
// WHAT: Imports ApiResponseDto + PickListDto.
using backend.Dtos;
// WHAT: Imports IHomeService.
using backend.Services.Interfaces;
// WHAT: Imports ControllerBase, [ApiController], [Route], [HttpGet], [FromQuery], Ok(), etc.
using Microsoft.AspNetCore.Mvc;

// WHAT: File-scoped namespace for controllers.
namespace backend.Controllers;

// WHAT: [ApiController] enables API behaviours: automatic 400 when validation fails,
//       binding-source inference, and requires attribute routing.
// UPDATED: was missing in your draft - without it (and [Route]) no endpoint would be mapped.
[ApiController]
// WHAT: Base route "api/Home" ([controller] = class name minus "Controller").
[Route("api/[controller]")]
// WHAT: Every action returns JSON.
[Produces("application/json")]
// WHAT: ControllerBase = controller without Razor-view support (right choice for an API).
public class HomeController : ControllerBase
{
    // WHAT: Injected service (via interface).
    // UPDATED: your draft held HomeRepository directly. Controllers now talk to the SERVICE
    //          layer, which talks to the repository (Controller -> Service -> Repository).
    private readonly IHomeService _homeService;

    // WHAT: Constructor injection - DI provides HomeService (registered in Program.cs).
    public HomeController(IHomeService homeService)
    {
        _homeService = homeService;
    }

    // WHAT: GET /api/Home/getPickList?fieldName=userType
    //       Returns the rows of [dbo].[usp_Get_Picklist_Master] for that field name.
    // WHY query string: fieldName is a FILTER, and query strings are the REST
    //       convention for filters.
    // WHAT: Route segment -> /api/Home/getPickList (routes are case-insensitive: /gETpicklist also works).
    // IMPROVE: REST style usually avoids verbs in URLs because the HTTP method (GET) already says
    //          "get" - e.g. [HttpGet("pickList")] -> GET /api/Home/pickList. Optional, your choice.
    [HttpGet("getPickList")]
    // WHAT: async Task<ActionResult<T>> - asynchronous, and T documents the success type.
    // NOTE: No CancellationToken parameter (by choice) - see the pros/cons in HomeRepository.cs.
    public async Task<ActionResult<ApiResponseDto<IReadOnlyList<PickListDto>>>> GetPickList(
        // WHAT: [FromQuery]     -> value comes from ?fieldName=...
        //       [Required]      -> missing/empty value = automatic 400 (thanks to [ApiController]).
        //       [StringLength]  -> max 100 chars, same as the SP parameter nvarchar(100).
        [FromQuery, Required, StringLength(100)] string fieldName)
    {
        // WHAT: Call the service (which calls the repository -> stored procedure).
        var items = await _homeService.GetPickListAsync(fieldName);

        // WHAT: Message depends on whether rows were found.
        // WHY : An empty pickList is NOT an error - return 200 with an empty array, so the
        //       frontend dropdown simply shows no options (404 would be wrong here).
        var message = items.Count > 0
            ? "PickList fetched successfully."
            : $"No pickList items found for '{fieldName}'.";

        // WHAT: HTTP 200 + the standard envelope.
        return Ok(ApiResponseDto<IReadOnlyList<PickListDto>>.Ok(items, message));
    }

    // IMPROVE (future CRUD in the same style):
    //   [HttpGet("pickList/{id:int}")]    -> GetPickListById   -> 200 / 404
    //   [HttpPost("pickList")]            -> CreatePickList([FromBody] CreatePickListDto dto) -> 201 CreatedAtAction(...)
    //   [HttpPut("pickList/{id:int}")]    -> UpdatePickList(int id, [FromBody] UpdatePickListDto dto) -> 200 / 404
    //   [HttpDelete("pickList/{id:int}")] -> DeletePickList(int id) -> 200 / 404
    // Use separate request DTOs for create/update (never bind straight to the table model).
    // Add [Authorize] once OAuth/JWT authentication is configured.
}
