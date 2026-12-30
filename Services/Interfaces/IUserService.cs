// ============================================================================
// IUserService.cs  -  CURRENTLY EMPTY (placeholder)
// WHAT: Intended to be the contract for the SERVICE (business-logic) layer for users.
// WHY : Keeps rules out of controllers and SQL out of services:
//         Controller (HTTP)  ->  IUserService (rules)  ->  IUserRepository (database)
//       e.g. "on first OAuth login, create the user; otherwise update last-login time"
//       belongs here, not in the controller or the repository.
//
// IMPROVE / suggested content:
//
//   namespace backend.Services.Interfaces;
//
//   public interface IUserService
//   {
//       Task<UserDto?> GetByIdAsync(int id, CancellationToken ct = default);
//       Task<UserDto>  GetOrCreateFromExternalLoginAsync(ExternalLoginInfo info, CancellationToken ct = default);
//   }
//
// Return DTOs (data transfer objects), not database entities, so internal columns
// (password hashes, tokens) are never accidentally sent to clients.
// You will also need a Services/UserService.cs implementing it, registered with
//   builder.Services.AddScoped<IUserService, UserService>();
// ============================================================================
