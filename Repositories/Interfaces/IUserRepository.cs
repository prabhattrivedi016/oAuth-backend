// ============================================================================
// IUserRepository.cs  -  CURRENTLY EMPTY (placeholder)
// WHAT: Intended to be the contract for user data access.
// WHY : Controllers/services should depend on this INTERFACE, not on UserRepository directly.
//       Benefits: easy mocking in unit tests, can swap the implementation (Dapper -> EF Core)
//       without touching callers (Dependency Inversion principle).
//
// IMPROVE / suggested content:
//
//   namespace backend.Repositories.Interfaces;
//
//   public interface IUserRepository
//   {
//       Task<User?> GetByIdAsync(int id, CancellationToken ct = default);
//       Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);
//       Task<int>   CreateAsync(User user, CancellationToken ct = default);
//   }
//
// For an OAuth backend you will likely also need something like
//   Task<User?> GetByExternalLoginAsync(string provider, string providerUserId);
// to find a user by their Google/Microsoft/GitHub account id.
//
// Then: `public class UserRepository : IUserRepository` and in Program.cs
//       builder.Services.AddScoped<IUserRepository, UserRepository>();
// ============================================================================
