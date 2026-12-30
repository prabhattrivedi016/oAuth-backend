// ============================================================================
// Program.cs - the ENTRY POINT of the ASP.NET Core application.
// In .NET 6+ this uses "top-level statements": there is no `class Program` or
// `static void Main` - the compiler generates them for you. Everything in this
// file runs once, top to bottom, when the app starts.
// The file has two halves:
//   1) "builder" phase  -> register configuration + services (DI container)
//   2) "app" phase      -> build the app and configure the HTTP request pipeline
// ============================================================================

// WHAT: Imports the namespace that contains IDbConnectionfactory / DbConnectionFactory.
// WHY : So we can write `DbConnectionFactory` instead of `backend.Data.DbConnectionFactory`.
// IMPROVE: Common usings like this can be moved to a GlobalUsings.cs file
//          (`global using backend.Data;`) so every file gets them automatically.
using backend.Data;

// WHAT: Imports the namespace that contains UserRepository.
// WHY : Needed for the `AddScoped<UserRepository>()` registration below.
using backend.Repositories;

// WHAT: Creates a WebApplicationBuilder. It pre-loads configuration
//       (appsettings.json, appsettings.{Environment}.json, user-secrets in Development,
//       environment variables, command-line args), logging, and the DI container.
// WHY : Every ASP.NET Core minimal-hosting app starts here.
// `args` = the command-line arguments passed to the app (e.g. --urls http://localhost:6000).
var builder = WebApplication.CreateBuilder(args);


// secret configuration
// WHAT: Adds an extra JSON configuration source: secrets.json (holds the DB connection string).
//   optional: true        -> app will NOT crash if the file is missing.
//   reloadOnChange: true  -> if you edit the file while the app runs, config is reloaded.
// WHY : To keep the connection string out of appsettings.json.
// IMPROVE:
//   * secrets.json sits INSIDE the project folder, so it is easy to commit to git by
//     mistake. Prefer the built-in User Secrets tool for local dev:
//         dotnet user-secrets init
//         dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<value>"
//     (CreateBuilder already loads user-secrets in Development - no code needed),
//     and use environment variables / Azure Key Vault in production.
//   * Because this source is added LAST, it overrides environment variables and
//     command-line args - usually you want env vars to win in production.
//   * If you keep the file, add `secrets.json` to .gitignore.
//   * The path is relative to the content root, so it silently does nothing if the
//     app is started from another folder (optional: true hides that).
builder.Configuration.AddJsonFile("secrets.json", optional: true, reloadOnChange: true);

// Add services to the container.
// WHAT: Registers MVC controller services (routing to controllers, model binding,
//       validation, JSON formatters) so classes in /Controllers work.
// WHY : Without this, [ApiController] classes would never be discovered.
builder.Services.AddControllers();

// dependency injection
// WHAT: Registers UserRepository in the DI container with a SCOPED lifetime
//       (one instance per HTTP request).
// WHY : So controllers can receive UserRepository through their constructor.
// IMPROVE:
//   * Register against an interface: AddScoped<IUserRepository, UserRepository>()
//     (IUserRepository.cs already exists but is empty). Controllers then depend on the
//     abstraction, which makes unit testing / mocking easy.
//   * DatabaseTestRepository is NOT registered, so it can never be injected.
//     Either register it (AddScoped<DatabaseTestRepository>()) or delete it.
//   * As the project grows, move registrations into an extension method, e.g.
//     builder.Services.AddDataAccess(); to keep Program.cs short.
builder.Services.AddScoped<UserRepository>();


// Register Database Connection Factory
// WHAT: When someone asks for IDbConnectionfactory, DI gives them a DbConnectionFactory.
//       Scoped = new factory per request.
// WHY : Repositories create SQL connections through this factory instead of
//       `new SqlConnection(...)` everywhere - one place owns the connection string.
// IMPROVE:
//   * The factory holds no per-request state (only IConfiguration), so it can be a
//     Singleton: AddSingleton<IDbConnectionFactory, DbConnectionFactory>().
//     (ADO.NET connection pooling already happens inside SqlClient.)
//   * Interface name has a typo: "IDbConnectionfactory" (small f). Rename to
//     IDbConnectionFactory to match the file name and .NET naming conventions.
builder.Services.AddScoped<IDbConnectionfactory, DbConnectionFactory>();


//swagger
// WHAT: Lets ASP.NET Core describe your endpoints (metadata) for API explorers.
// WHY : Swagger needs this to discover endpoints (required for minimal APIs; harmless with controllers).
builder.Services.AddEndpointsApiExplorer();

// WHAT: Registers the Swagger/OpenAPI document generator (from Swashbuckle package).
// WHY : Generates swagger.json describing every endpoint so you can test them in a browser UI.
// IMPROVE: Once OAuth/JWT is added, configure a security definition here
//          (c.AddSecurityDefinition("Bearer", ...)) so you can send tokens from Swagger UI.
builder.Services.AddSwaggerGen();

// WHAT: Builds the WebApplication from everything registered above.
// WHY : After this line the service collection is locked; now we configure the pipeline.
var app = builder.Build();

// Configure the HTTP request pipeline.
// (Middleware runs IN THE ORDER it is added below, for every request.)

// WHAT: Only true when ASPNETCORE_ENVIRONMENT = "Development" (set in launchSettings.json).
// WHY : Swagger exposes your whole API surface - normally hidden in production.
if (app.Environment.IsDevelopment())
{
    // WHAT: Serves the generated OpenAPI JSON at /swagger/v1/swagger.json.
    app.UseSwagger();
    // WHAT: Serves the interactive Swagger web page at /swagger.
    app.UseSwaggerUI();
}
// IMPROVE: Add a global exception handler for non-dev environments, e.g.
//          builder.Services.AddProblemDetails(); + app.UseExceptionHandler();
//          so controllers don't need try/catch everywhere and never leak ex.Message.

// WHAT: Redirects plain http:// requests to https://.
// WHY : Security - tokens/passwords must never travel unencrypted.
// NOTE: With the "http" launch profile there is no HTTPS port, so this logs a warning
//       and does nothing. Use the "https" profile. Consider app.UseHsts() in production.
app.UseHttpsRedirection();

// WHAT: Adds the authorization middleware, which enforces [Authorize] attributes.
// WHY : Template default.
// IMPROVE: This is an OAuth project, but NO authentication is configured yet, so
//          [Authorize] could never succeed. You will need:
//            builder.Services.AddAuthentication(...).AddJwtBearer(...) (or AddOAuth/OpenIdConnect)
//            builder.Services.AddAuthorization();
//            app.UseAuthentication();   // MUST come BEFORE UseAuthorization
//          Also add app.UseCors(...) here if a separate frontend (e.g. React) calls this API.
app.UseAuthorization();

// WHAT: Maps attribute-routed controller actions (e.g. [Route("api/[controller]")]) to endpoints.
// WHY : Without this, no controller endpoint would be reachable.
app.MapControllers();

// WHAT: Starts the Kestrel web server and blocks until the app is shut down (Ctrl+C).
// WHY : Last line - nothing after it runs until shutdown.
app.Run();
