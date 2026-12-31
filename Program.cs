// ============================================================================
// Program.cs - the ENTRY POINT of the ASP.NET Core application.
// Top-level statements: the compiler generates `class Program` / `Main` for you.
// Two halves:
//   1) "builder" phase -> configuration + register services in the DI container
//   2) "app" phase     -> build the app and configure the HTTP request pipeline (middleware)
//
// HOW TO ADD A NEW FEATURE (e.g. Product CRUD) - follow the Home example:
//   Dtos/ProductDto.cs
//   Repositories/Interfaces/IProductRepository.cs + Repositories/ProductRepository.cs   (SQL / SPs)
//   Services/Interfaces/IProductService.cs        + Services/ProductService.cs         (business rules)
//   Controllers/ProductController.cs                                                   (HTTP)
//   + two AddScoped lines below.
// ============================================================================

// WHAT: Imports IDbConnectionFactory / DbConnectionFactory.
using backend.Data;
// WHAT: Imports ApiResponseDto (used for the custom 400 response below).
using backend.Dtos;
// WHAT: Imports GlobalExceptionHandler.
using backend.Middleware;
// WHAT: Imports repository implementations (HomeRepository, UserRepository, DatabaseTestRepository).
using backend.Repositories;
// WHAT: Imports repository interfaces.
using backend.Repositories.Interfaces;
// WHAT: Imports service implementations (HomeService).
using backend.Services;
// WHAT: Imports service interfaces.
using backend.Services.Interfaces;
// WHAT: Imports ApiBehaviorOptions / BadRequestObjectResult (custom validation response).
using Microsoft.AspNetCore.Mvc;

// WHAT: Creates the builder: loads appsettings.json, appsettings.{Environment}.json, user-secrets
//       (Development), environment variables and command-line args; sets up logging + DI.
var builder = WebApplication.CreateBuilder(args);


// ---------------------------------------------------------------------------
// CONFIGURATION
// ---------------------------------------------------------------------------

// WHAT: Adds secrets.json (holds ConnectionStrings:DefaultConnection) as a config source.
//   optional: true       -> no crash if the file is missing (e.g. on a server using env vars).
//   reloadOnChange: true -> edits are picked up while the app runs.
// NOTE: secrets.json is listed in .gitignore - good, keep it that way.
// IMPROVE: prefer `dotnet user-secrets` locally and environment variables / Key Vault in production.
//          Being added LAST, this file overrides environment variables.
builder.Configuration.AddJsonFile("secrets.json", optional: true, reloadOnChange: true);


// ---------------------------------------------------------------------------
// FRAMEWORK SERVICES
// ---------------------------------------------------------------------------

// WHAT: Registers MVC controller services (routing, model binding, validation, JSON).
builder.Services.AddControllers()
    // WHAT: Customise [ApiController] behaviour.
    .ConfigureApiBehaviorOptions(options =>
    {
        // WHAT: Replaces the default validation-error body (ProblemDetails) with our ApiResponseDto format.
        // WHY : The frontend gets the SAME response shape for success, validation errors and server errors.
        options.InvalidModelStateResponseFactory = context =>
        {
            // WHAT: Collect each invalid field and its error messages.
            var errors = context.ModelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .ToDictionary(
                    entry => entry.Key,
                    entry => entry.Value!.Errors.Select(error => error.ErrorMessage).ToArray());

            // WHAT: Return HTTP 400 with the envelope.
            return new BadRequestObjectResult(
                ApiResponseDto<Dictionary<string, string[]>>.Fail("Validation failed.", errors));
        };
    });

// WHAT: Registers our global exception handler (turns any unhandled exception into a 500 envelope).
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
// WHAT: Registers ProblemDetails services - required by app.UseExceptionHandler() in .NET 8
//       when no error-page path is given.
builder.Services.AddProblemDetails();


// ---------------------------------------------------------------------------
// DEPENDENCY INJECTION - our own classes
// Lifetimes:  Singleton = one for the whole app | Scoped = one per HTTP request | Transient = new every time
// ---------------------------------------------------------------------------

// WHAT: Connection factory as SINGLETON.
// WHY : It only holds the (immutable) connection string - safe to share. Connection pooling is
//       done by SqlClient anyway.
// UPDATED: was AddScoped (unnecessary - the factory has no per-request state).
builder.Services.AddSingleton<IDbConnectionFactory, DbConnectionFactory>();

// WHAT: Repositories - SCOPED (one per request), registered against their INTERFACES.
// WHY : Consumers depend on abstractions -> mockable in unit tests.
// UPDATED: DatabaseTestRepository was not registered before (now it is, via its interface).
builder.Services.AddScoped<IDatabaseTestRepository, DatabaseTestRepository>();
// WHAT: UserRepository - unchanged, registered as a concrete class as before (user feature not started yet).
// IMPROVE: when you build the user feature, register it via an interface like the others.
builder.Services.AddScoped<UserRepository>();
builder.Services.AddScoped<IHomeRepository, HomeRepository>();

// WHAT: Services (business layer) - SCOPED, registered against interfaces.
builder.Services.AddScoped<IHomeService, HomeService>();
// IMPROVE: once there are many registrations, move them into extension methods
//          (e.g. builder.Services.AddRepositories().AddApplicationServices();).


// ---------------------------------------------------------------------------
// SWAGGER
// ---------------------------------------------------------------------------

// WHAT: Exposes endpoint metadata so Swagger can discover endpoints.
builder.Services.AddEndpointsApiExplorer();
// WHAT: Generates the OpenAPI (swagger.json) document.
// IMPROVE: add a Bearer security definition here when OAuth/JWT is added.
builder.Services.AddSwaggerGen();

// WHAT: Builds the app. The service registrations are now locked.
var app = builder.Build();


// ---------------------------------------------------------------------------
// HTTP REQUEST PIPELINE (middleware runs in THIS order for every request)
// ---------------------------------------------------------------------------

// WHAT: FIRST middleware - catches exceptions thrown by everything after it and hands them
//       to GlobalExceptionHandler. Must be early so it wraps the whole pipeline.
app.UseExceptionHandler();

// WHAT: Swagger only in Development (ASPNETCORE_ENVIRONMENT=Development, set in launchSettings.json).
if (app.Environment.IsDevelopment())
{
    // WHAT: Serves /swagger/v1/swagger.json.
    app.UseSwagger();
    // WHAT: Serves the interactive test page at /swagger.
    app.UseSwaggerUI();
}

// WHAT: Redirects http -> https. Needs the "https" launch profile to know the https port
//       (with the "http" profile it only logs a warning).
// IMPROVE: add app.UseHsts() for non-development environments.
app.UseHttpsRedirection();

// IMPROVE: add app.UseCors("frontend") here if a separate frontend (React/Angular) calls this API.
// IMPROVE: add app.UseAuthentication() HERE (before UseAuthorization) once OAuth/JWT is configured.

// WHAT: Enforces [Authorize] attributes (no authentication is configured yet).
app.UseAuthorization();

// WHAT: Maps controller actions to their routes.
app.MapControllers();

// WHAT: Starts Kestrel and blocks until shutdown.
app.Run();
