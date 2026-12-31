// ============================================================================
// IHomeService.cs
// CONTRACT for the Home SERVICE (business-logic) layer. The controller depends on
// this interface, not on HomeService, so it can be mocked in controller unit tests.
// ============================================================================

// WHAT: Imports PickListDto.
using backend.Dtos;

// WHAT: Namespace for service interfaces (matches folder Services/Interfaces).
namespace backend.Services.Interfaces;

// WHAT: Service contract - one method per business operation.
public interface IHomeService
{
    // WHAT: Returns pickList items for a field (e.g. "userType").
    Task<IReadOnlyList<PickListDto>> GetPickListAsync(string fieldName);
}
