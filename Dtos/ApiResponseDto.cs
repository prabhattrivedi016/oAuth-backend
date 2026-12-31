// ============================================================================
// ApiResponseDto.cs
// The ONE response "envelope" every endpoint returns: Success, Message and Data.
// DTO = Data Transfer Object: a plain class whose only job is to carry data over the wire.
// ============================================================================

// WHAT: Namespace for all DTOs.
// UPDATED: was "backend.Dto" - changed to "backend.Dtos" to match the folder name (.NET convention).
namespace backend.Dtos;

// WHAT: GENERIC response class - <T> is the type of the Data property.
// WHY (UPDATED): Previously Data was `object?`. That works at runtime, but:
//   - Swagger could not show what "data" contains (it just showed "object").
//   - The compiler could not check you put the right type in.
//   With <T>, ApiResponseDto<List<PickListDto>> documents itself in Swagger and is type-safe.
//   You can still return a single object, a list, a string, a number or null - just pick T.
public class ApiResponseDto<T>
{
    // WHAT: true when the request succeeded, false on validation/server errors.
    // WHY : Lets the frontend branch quickly without inspecting the HTTP status code.
    public bool Success { get; set; }

    // WHAT: Human-readable message ("PickList fetched successfully.", "Validation failed." ...).
    // WHY : `= string.Empty` avoids null (Nullable is enabled in backend.csproj).
    public string Message { get; set; } = string.Empty;

    // WHAT: The actual payload. Nullable because error responses usually carry no data.
    public T? Data { get; set; }

    // WHAT: Helper ("static factory method") to build a success response in one line:
    //         return Ok(ApiResponseDto<List<PickListDto>>.Ok(items, "Fetched."));
    // WHY : Avoids repeating `new ApiResponseDto<T> { Success = true, ... }` in every action.
    public static ApiResponseDto<T> Ok(T? data, string message = "Request completed successfully.") =>
        new() { Success = true, Message = message, Data = data };

    // WHAT: Helper to build a failure response. `data` can carry extra info (e.g. validation errors).
    public static ApiResponseDto<T> Fail(string message, T? data = default) =>
        new() { Success = false, Message = message, Data = data };
}
