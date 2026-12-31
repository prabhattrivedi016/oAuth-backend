// ============================================================================
// HomeService.cs
// SERVICE layer for Home: sits between the controller (HTTP) and the repository (SQL).
// Business rules live HERE: input normalisation, validation beyond simple attributes,
// combining several repository calls, caching, permission checks, etc.
// Today the logic is small, but having the layer now means future CRUD rules have a home
// and controllers/repositories stay thin.
// ============================================================================

// WHAT: Imports PickListDto.
using backend.Dtos;
// WHAT: Imports IHomeRepository (dependency).
using backend.Repositories.Interfaces;
// WHAT: Imports IHomeService (contract we implement).
using backend.Services.Interfaces;

// WHAT: Namespace for service implementations.
namespace backend.Services;

// WHAT: Implements IHomeService. Registered in Program.cs as AddScoped<IHomeService, HomeService>().
public sealed class HomeService : IHomeService
{
    // WHAT: Injected repository (via its interface).
    private readonly IHomeRepository _homeRepository;

    // WHAT: Constructor injection.
    public HomeService(IHomeRepository homeRepository)
    {
        _homeRepository = homeRepository;
    }

    // WHAT: Gets pickList items for the given field.
    public async Task<IReadOnlyList<PickListDto>> GetPickListAsync(string fieldName)
    {
        // WHAT: Business-level guard. The controller already validates, but the service may be
        //       called from other places later (another controller, a background job).
        // WHY : ArgumentException.ThrowIfNullOrWhiteSpace (.NET 8) throws with the parameter name.
        ArgumentException.ThrowIfNullOrWhiteSpace(fieldName);

        // WHAT: Normalise input - "  userType " becomes "userType".
        var normalizedFieldName = fieldName.Trim();

        // WHAT: Delegate the data access to the repository.
        return await _homeRepository.GetPickListAsync(normalizedFieldName);

        // IMPROVE: PickLists rarely change - cache them with IMemoryCache (or HybridCache in .NET 9+):
        //   return await _cache.GetOrCreateAsync($"pickList:{normalizedFieldName}", entry => {
        //       entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30);
        //       return _homeRepository.GetPickListAsync(normalizedFieldName); });
    }
}
