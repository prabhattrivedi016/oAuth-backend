// ============================================================================
// UserController.cs  -  CURRENTLY EMPTY (placeholder)
// WHAT: Intended to be the API controller for user endpoints (e.g. /api/users).
// WHY : Controllers are the HTTP layer: they receive requests, validate input,
//       call a SERVICE, and translate the result into HTTP responses.
//       They should NOT contain SQL or business rules.
//
// IMPROVE / suggested shape once IUserService is implemented:
//
//   using backend.Services.Interfaces;
//   using Microsoft.AspNetCore.Authorization;
//   using Microsoft.AspNetCore.Mvc;
//
//   namespace backend.Controllers;
//
//   [ApiController]
//   [Route("api/users")]
//   [Authorize]                                   // once OAuth/JWT authentication is configured
//   public class UserController(IUserService userService) : ControllerBase
//   {
//       [HttpGet("{id:int}")]
//       public async Task<IActionResult> GetById(int id)
//       {
//           var user = await userService.GetByIdAsync(id);
//           return user is null ? NotFound() : Ok(user);
//       }
//   }
//
// Layering:  Controller  ->  IUserService (business rules)  ->  IUserRepository (SQL via Dapper)
// An empty .cs file compiles fine, but either implement it or delete it to avoid clutter.
// ============================================================================
