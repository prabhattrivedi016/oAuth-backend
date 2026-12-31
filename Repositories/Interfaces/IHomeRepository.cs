// ============================================================================
// IHomeRepository.cs
// CONTRACT for the Home data-access layer. The service depends on THIS interface,
// not on HomeRepository, so it can be mocked in unit tests or reimplemented later.
// ============================================================================

// WHAT: Imports PickListDto (the row type returned).
using backend.Dtos;

// WHAT: Namespace for repository interfaces (matches folder Repositories/Interfaces).
namespace backend.Repositories.Interfaces;

// WHAT: Repository contract. Add one method per stored procedure / query as you build CRUD:
//         Task<int>  CreatePickListAsync(...);  Task<bool> UpdatePickListAsync(...);  etc.
public interface IHomeRepository
{
    // WHAT: Executes [dbo].[usp_Get_Picklist_Master] for one fieldName and returns all rows.
    // WHY : - Task<...>          = asynchronous: the thread is freed while SQL Server works.
    //       - IReadOnlyList<...> = caller gets a materialised list it cannot accidentally modify.
    // NOTE: No CancellationToken parameter (by choice) - see the explanation in HomeRepository.cs.
    Task<IReadOnlyList<PickListDto>> GetPickListAsync(string fieldName);
}
