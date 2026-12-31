// ============================================================================
// PickListDto.cs
// One row returned by [dbo].[usp_Get_Picklist_Master] (PickList Master table).
// SP result columns:  id int NOT NULL | name varchar(50) NULL | value varchar(50) NULL
// ============================================================================

// WHAT: Same namespace as the other DTOs.
namespace backend.Dtos;

// WHAT: Plain data class. Dapper creates one PickListDto per row and fills the properties.
// WHY : Dapper matches SQL column names to property names CASE-INSENSITIVELY, so the SQL
//       columns id/name/value map to Id/Name/Value automatically - no mapping code needed.
//       ASP.NET Core then serialises them to JSON in camelCase: { "id", "name", "value" }.
// IMPROVE: If a column name ever differs from the property name, alias it in SQL
//          (SELECT PickId AS Id ...) rather than adding mapping code here.
public class PickListDto
{
    // WHAT: Primary key of the pickList row. `int` (not int?) because the column is NOT NULL.
    public int Id { get; set; }

    // WHAT: Display text shown to the user (e.g. "Admin").
    // WHY : `string?` because the column allows NULL - the compiler then reminds callers to handle null.
    public string? Name { get; set; }

    // WHAT: The underlying value stored/sent back (e.g. "ADMIN").
    public string? Value { get; set; }
}
