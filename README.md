# backend — Learning Guide

This guide explains **everything in this project from the very basics**: what every file does,
how a request flows through the code, and what each C# keyword (`class`, `interface`,
`private`, `readonly`, constructor, `async`, `await` …) means.

Read it top to bottom once. After that, use it as a reference while you write new CRUD
operations yourself.

---

## Table of contents

1. [What this project is](#1-what-this-project-is)
2. [How to run it](#2-how-to-run-it)
3. [Folder structure](#3-folder-structure)
4. [C# basics used in this project](#4-c-basics-used-in-this-project)
5. [ASP.NET Core basics](#5-aspnet-core-basics)
6. [The layered architecture: Controller → Service → Repository](#6-the-layered-architecture-controller--service--repository)
7. [Full request flow, step by step (getPickList)](#7-full-request-flow-step-by-step-getpicklist)
8. [File-by-file explanation](#8-file-by-file-explanation)
9. [The standard response format (ApiResponseDto)](#9-the-standard-response-format-apiresponsedto)
10. [Error handling](#10-error-handling)
11. [CancellationToken: why it is not used (yet)](#11-cancellationtoken-why-it-is-not-used-yet)
12. [How to add a new CRUD operation yourself](#12-how-to-add-a-new-crud-operation-yourself)
13. [Common mistakes and how to fix them](#13-common-mistakes-and-how-to-fix-them)
14. [Glossary](#14-glossary)
15. [Self-check questions](#15-self-check-questions)

---

## 1. What this project is

A **Web API** built with **ASP.NET Core (.NET 8)**. A Web API is a program that:

1. waits for **HTTP requests** (for example from a React/Angular frontend, Postman, or a browser),
2. does some work (usually reads/writes a **SQL Server database**),
3. sends back an **HTTP response**, usually in **JSON** format.

Technologies:

| Technology | What it is | Why we use it |
|---|---|---|
| **C#** | The programming language | Main language of .NET |
| **.NET 8** | The runtime + libraries that run C# code | Long-term-support version |
| **ASP.NET Core** | The web framework inside .NET | Handles HTTP, routing, JSON, DI |
| **SQL Server** | The database | Stores data (e.g. the PickList Master table) |
| **Microsoft.Data.SqlClient** | The SQL Server driver | Lets C# open connections to SQL Server |
| **Dapper** | A small "micro-ORM" library | Runs SQL / stored procedures and converts rows into C# objects |
| **Swagger (Swashbuckle)** | API documentation + test page | Lets you test endpoints in the browser at `/swagger` |

Current endpoints:

| Method | URL | What it does |
|---|---|---|
| GET | `/api/Home/getPickList?fieldName=userType` | Runs `EXEC [dbo].usp_Get_Picklist_Master @fieldName='userType'` and returns the rows |
| GET | `/api/DatabaseTest/TestConnection` | Checks that the app can reach the database |

---

## 2. How to run it

### First time on a new computer

1. Install the **.NET 8 SDK** (check with `dotnet --version`).
2. Create `secrets.json` in the project root (it is in `.gitignore`, so it is **not** in git):

   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Server=YOUR_SERVER;Database=YOUR_DB;User Id=...;Password=...;TrustServerCertificate=True"
     }
   }
   ```

3. Run the app:

   ```bash
   dotnet run --launch-profile http
   ```

4. Open `http://localhost:5075/swagger` in the browser and try the endpoints,
   **or** open `backend.http` in VS Code / Visual Studio and click **Send Request**.

### Every time you change code

Stop the app (**Ctrl + C**) and run it again. If the build says
*"The process cannot access the file backend.exe because it is being used by another process"*,
an old copy of the app is still running — stop it first.

---

## 3. Folder structure

```
backend/
├── Program.cs                     ← START of the app: configuration, DI registrations, pipeline
├── backend.csproj                 ← Project file: .NET version + NuGet packages
├── appsettings.json               ← Non-secret settings (logging, allowed hosts)
├── appsettings.Development.json   ← Settings used only in Development
├── secrets.json                   ← SECRET settings (connection string) – NOT in git
├── backend.http                   ← Ready-made test requests
├── Properties/
│   └── launchSettings.json        ← How "dotnet run" starts the app locally (ports, environment)
│
├── Controllers/                   ← HTTP layer: receives requests, returns responses
│   ├── HomeController.cs          ← GET /api/Home/getPickList
│   ├── DatabaseTestController.cs  ← GET /api/DatabaseTest/TestConnection
│   └── UserController.cs          ← (empty – not started yet)
│
├── Services/                      ← BUSINESS layer: rules, validation, combining data
│   ├── Interfaces/
│   │   ├── IHomeService.cs        ← contract (what the service can do)
│   │   └── IUserService.cs        ← (placeholder)
│   └── HomeService.cs             ← implementation (how it does it)
│
├── Repositories/                  ← DATA layer: talks to SQL Server
│   ├── Interfaces/
│   │   ├── IHomeRepository.cs
│   │   ├── IDatabaseTestRepository.cs
│   │   └── IUserRepository.cs     ← (placeholder)
│   ├── HomeRepository.cs          ← calls usp_Get_Picklist_Master
│   ├── DatabaseTestRepository.cs  ← runs SELECT 1
│   └── UserRepository.cs          ← (not used by any feature yet)
│
├── Data/                          ← Database plumbing
│   ├── IDbConnectionFactory.cs    ← contract: "I can create a DB connection"
│   └── DbConnectionFactory.cs     ← creates SqlConnection using the connection string
│
├── Dtos/                          ← Data Transfer Objects (shapes of data we send/receive)
│   ├── ApiResponseDto.cs          ← { success, message, data } wrapper for every response
│   └── PickListDto.cs             ← one row of the PickList Master table (id, name, value)
│
├── Middleware/
│   └── GlobalExceptionHandler.cs  ← catches ANY error and returns a clean 500 response
│
├── bin/ , obj/                    ← Build output – generated, never edit, not in git
```

> Every `.cs` file also has **line-by-line comments** (`// WHAT`, `// WHY`, `// IMPROVE`).
> This README explains the big picture; the comments explain individual lines.

---

## 4. C# basics used in this project

This section explains every language feature that appears in the code, using examples
**from this project**.

### 4.1 `using` (at the top of a file)

```csharp
using backend.Dtos;
using Dapper;
```

A `using` line imports a **namespace** so you can write short names.
Without `using backend.Dtos;` you would have to write `backend.Dtos.PickListDto` every time.

> `ImplicitUsings` is enabled in `backend.csproj`, so common namespaces like `System`,
> `System.Linq` and `Microsoft.AspNetCore.Http` are imported automatically.

### 4.2 `namespace`

```csharp
namespace backend.Repositories;
```

A namespace is like a **folder name for code**. It groups related classes and avoids name clashes
(two classes can both be called `HomeService` if they are in different namespaces).
The convention is: namespace = project name + folder path. The form ending with `;` is called
a **file-scoped namespace** — it applies to the whole file and saves one level of indentation.

### 4.3 `class`

```csharp
public class HomeController : ControllerBase
{
    ...
}
```

A **class** is a blueprint. It describes **data** (fields, properties) and **behaviour** (methods).
At runtime, the program creates **objects** (also called **instances**) from the class.

`: ControllerBase` means HomeController **inherits** from `ControllerBase` — it gets all its
features for free (like the `Ok()` method).

### 4.4 `interface`

```csharp
public interface IHomeService
{
    Task<IReadOnlyList<PickListDto>> GetPickListAsync(string fieldName);
}
```

An **interface** is a **contract**: a list of methods *without* code. It says **what** can be done,
not **how**. A class that implements it must provide the code:

```csharp
public sealed class HomeService : IHomeService   // ": IHomeService" = "I promise to implement it"
{
    public async Task<IReadOnlyList<PickListDto>> GetPickListAsync(string fieldName) { ...code... }
}
```

**Why use interfaces?**

* The controller only knows `IHomeService`, not `HomeService`. You can change or replace
  `HomeService` without touching the controller.
* In **unit tests** you can give the controller a *fake* `IHomeService` that returns test data
  without a database.
* Dependency Injection (section 5.2) maps the interface to the real class.

Naming convention: interface names start with **`I`** (`IHomeService`, `IHomeRepository`).

### 4.5 Access modifiers: `public`, `private`

| Keyword | Who can use it |
|---|---|
| `public` | Any code anywhere |
| `private` | Only code **inside the same class** |

```csharp
private readonly IHomeService _homeService;   // only HomeController can see this field
public HomeController(IHomeService homeService) // anyone (DI) can call this constructor
```

**Rule:** make everything `private` unless something outside really needs it. This is called
**encapsulation** — hiding the inner details of a class.

### 4.6 Fields, `readonly`, and the `_underscore` convention

```csharp
private readonly IHomeRepository _homeRepository;
```

* A **field** is a variable that belongs to the object and lives as long as the object.
* **`readonly`** means the field can be set **only in the constructor**. After that it can
  never change. This prevents bugs where someone accidentally replaces it.
* The **`_` prefix** is a naming convention for private fields, so you can see at a glance
  that `_homeRepository` is a field and `homeRepository` (no underscore) is a parameter.

### 4.7 `const`

```csharp
private const string GetPickListMasterSp = "[dbo].[usp_Get_Picklist_Master]";
```

A **constant** is a value fixed at compile time. It can never change. We keep the stored
procedure name in one place so it is not mistyped in several methods.

### 4.8 Constructor

```csharp
public HomeService(IHomeRepository homeRepository)
{
    _homeRepository = homeRepository;
}
```

A **constructor** is a special method that runs **once, when the object is created**.

* It has the **same name as the class** and **no return type**.
* Its job is to put the object into a valid starting state — here, to store the repository
  it needs.

**Who calls the constructor?** Not you! ASP.NET Core's **Dependency Injection container**
creates the object and passes the parameters automatically (section 5.2). This pattern is called
**constructor injection**.

### 4.9 Properties

```csharp
public bool Success { get; set; }
public string Message { get; set; } = string.Empty;
public T? Data { get; set; }
```

A **property** looks like a field from outside but is accessed through `get` (read) and
`set` (write). DTOs use properties because the JSON serializer reads/writes properties.
`= string.Empty` gives a default value so `Message` is never `null`.

### 4.10 Methods

```csharp
public async Task<IReadOnlyList<PickListDto>> GetPickListAsync(string fieldName)
{
    ...
}
```

Read it left to right:

| Part | Meaning |
|---|---|
| `public` | anyone can call it |
| `async` | the method uses `await` inside |
| `Task<IReadOnlyList<PickListDto>>` | **return type**: "a future result that will be a read-only list of PickListDto" |
| `GetPickListAsync` | method name (the `Async` suffix is a convention for async methods) |
| `(string fieldName)` | **parameter**: input value of type `string` |

### 4.11 `async`, `await`, and `Task`

Talking to a database takes time (milliseconds to seconds). There are two ways to wait:

* **Synchronous** (`connection.Open()`): the thread sits and does nothing until the DB answers.
  A web server has a limited number of threads; if all of them are waiting, new requests queue up.
* **Asynchronous** (`await connection.OpenAsync()`): the thread is **released** to handle other
  requests while the database works. When the result arrives, the method continues.

```csharp
var items = await _homeService.GetPickListAsync(fieldName);
```

* `Task<T>` = "a promise of a T in the future" (like a JavaScript `Promise`).
* `await` = "pause this method here until the Task finishes, then give me the T".
* A method that uses `await` must be marked `async`, and usually returns `Task` or `Task<T>`.

**Rule:** once something is async, make the whole chain async
(controller → service → repository). Never use `.Result` or `.Wait()` — they block and can deadlock.

### 4.12 Generics: `<T>`

```csharp
public class ApiResponseDto<T>
{
    public T? Data { get; set; }
}
```

`T` is a **placeholder type**. You fill it in when you use the class:

* `ApiResponseDto<IReadOnlyList<PickListDto>>` → `Data` is a list of pickList rows
* `ApiResponseDto<object>` → `Data` can be anything (used for errors)

You already use generics all the time: `List<string>`, `Task<int>`, `ILogger<HomeController>`.

### 4.13 `static` methods

```csharp
public static ApiResponseDto<T> Ok(T? data, string message = "...") => new() { ... };
```

A **static** method belongs to the **class itself**, not to an object. You call it on the class
name: `ApiResponseDto<object>.Ok(null, "Done")`. Used here as a "factory" helper to build
responses in one line.

`string message = "..."` is an **optional parameter** with a default value.

### 4.14 `=>` (expression-bodied members and lambdas)

```csharp
public DbConnection CreateConnection() => new SqlConnection(_connectionString);
```

is exactly the same as:

```csharp
public DbConnection CreateConnection()
{
    return new SqlConnection(_connectionString);
}
```

`=>` is also used for **lambdas** (small inline functions), e.g. in `Program.cs`:
`entry => entry.Key` means "a function that takes `entry` and returns `entry.Key`".

### 4.15 `sealed`

```csharp
public sealed class HomeService : IHomeService
```

`sealed` = **no other class may inherit from this class**. These classes are not designed to be
extended, so we say so. (Small bonus: slightly faster method calls.)

### 4.16 `var`

```csharp
var items = await _homeService.GetPickListAsync(fieldName);
```

`var` lets the compiler figure out the type from the right side. `items` is still strongly typed
(`IReadOnlyList<PickListDto>`) — `var` is just shorter to write.

### 4.17 Nullable types: `?`

`Nullable` is enabled in `backend.csproj`, so the compiler warns about possible `null` bugs.

* `string Name` → must never be null
* `string? Name` → may be null (the `name` column in SQL allows NULL, so `PickListDto.Name` is `string?`)
* `int Id` → the `id` column is `NOT NULL`, so no `?`

### 4.18 `using` / `await using` (inside a method)

```csharp
await using var connection = _dbConnectionFactory.CreateConnection();
```

This is **different** from the `using` at the top of a file. Here it means:
**"automatically clean up (dispose) this object when the method ends"** — even if an error
happens. For a database connection, disposing **closes it and returns it to the connection pool**.
Forgetting this leaks connections until the pool is exhausted and the app stops working.

### 4.19 Ternary operator `? :` and string interpolation `$"..."`

```csharp
var message = items.Count > 0
    ? "PickList fetched successfully."
    : $"No pickList items found for '{fieldName}'.";
```

* `condition ? valueIfTrue : valueIfFalse` — a short `if/else` that produces a value.
* `$"...{fieldName}..."` inserts the variable's value into the string.

### 4.20 Attributes `[ ... ]`

```csharp
[ApiController]
[Route("api/[controller]")]
[HttpGet("getPickList")]
[FromQuery, Required, StringLength(100)] string fieldName
```

Attributes are **labels** attached to classes, methods or parameters. They don't run code by
themselves; the framework **reads** them and changes its behaviour (routing, validation,
Swagger documentation …). Each one is explained in section 8.

---

## 5. ASP.NET Core basics

### 5.1 `Program.cs` — the start of everything

When you run the app, .NET executes `Program.cs` from top to bottom. It has **two phases**:

```
┌──────────────────────── PHASE 1: BUILDER ────────────────────────┐
│ var builder = WebApplication.CreateBuilder(args);                 │
│   • load configuration (appsettings.json, secrets.json, env vars) │
│   • register services in the DI container (AddScoped, ...)        │
└───────────────────────────────────────────────────────────────────┘
                     var app = builder.Build();
┌──────────────────────── PHASE 2: APP ────────────────────────────┐
│   • configure the middleware pipeline (UseExceptionHandler, ...)  │
│   • map controllers                                               │
│   • app.Run();  → start the web server and wait for requests      │
└───────────────────────────────────────────────────────────────────┘
```

### 5.2 Dependency Injection (DI) — the most important concept

**Problem:** `HomeController` needs a `HomeService`, which needs a `HomeRepository`, which needs a
`DbConnectionFactory`, which needs the configuration. Creating all of that by hand with `new`
in every class would be messy and hard to change.

**Solution:** a **DI container**. You **register** each class once in `Program.cs`:

```csharp
builder.Services.AddSingleton<IDbConnectionFactory, DbConnectionFactory>();
builder.Services.AddScoped<IHomeRepository, HomeRepository>();
builder.Services.AddScoped<IHomeService, HomeService>();
```

Read `AddScoped<IHomeService, HomeService>()` as:
**"When someone asks for `IHomeService`, create a `HomeService` and give it to them."**

Then, when a request for `/api/Home/getPickList` arrives, ASP.NET Core sees that
`HomeController`'s constructor needs an `IHomeService`, so it builds the whole chain automatically:

```
DI container creates:
  DbConnectionFactory(IConfiguration)           ← Singleton, created once
      ↓ given to
  HomeRepository(IDbConnectionFactory)          ← Scoped, one per request
      ↓ given to
  HomeService(IHomeRepository)                  ← Scoped, one per request
      ↓ given to
  HomeController(IHomeService)                  ← created per request
```

You never write `new HomeService(...)` yourself.

> **If you forget to register a class**, the app throws an error like:
> *"Unable to resolve service for type 'IHomeService' while attempting to activate 'HomeController'"*.
> Fix: add the `AddScoped<...>` line in `Program.cs`.

### 5.3 Service lifetimes

| Lifetime | Method | How many instances | Used here for |
|---|---|---|---|
| **Singleton** | `AddSingleton` | **One** for the whole app, shared by all requests | `DbConnectionFactory` (it only stores the connection string, which never changes) |
| **Scoped** | `AddScoped` | **One per HTTP request** | Repositories and services |
| **Transient** | `AddTransient` | **New one every time** it is asked for | (not used yet) |

Rule of thumb: services and repositories → **Scoped**. Things with no changing state → can be
**Singleton**. Never inject a Scoped service into a Singleton.

### 5.4 Configuration

`IConfiguration` merges several sources. Later sources **override** earlier ones:

1. `appsettings.json`
2. `appsettings.Development.json` (only when the environment is Development)
3. environment variables, command-line arguments
4. `secrets.json` (added last in `Program.cs`)

`configuration.GetConnectionString("DefaultConnection")` reads the value at
`ConnectionStrings → DefaultConnection`.

### 5.5 Middleware pipeline

Every HTTP request passes through a chain of **middleware** components, **in the order they are
added** in `Program.cs`, and then the response travels back through them:

```
Request ──► UseExceptionHandler ──► UseHttpsRedirection ──► UseAuthorization ──► MapControllers (your controller)
Response ◄──────────────────────────────────────────────────────────────────────────────┘
```

`UseExceptionHandler()` is first so it can catch errors from **everything** after it.

### 5.6 Controllers, routing, model binding, validation

* **Controller**: a class whose public methods (**actions**) handle HTTP requests.
* **Routing**: decides which action runs for a URL.
  `[Route("api/[controller]")]` on `HomeController` + `[HttpGet("getPickList")]` on the method
  → `GET /api/Home/getPickList`. (`[controller]` = class name without the word "Controller".)
  Routes are **not** case-sensitive.
* **Model binding**: fills method parameters from the request. `[FromQuery] string fieldName`
  takes the value from `?fieldName=userType`.
* **Validation**: `[Required]` and `[StringLength(100)]` are checked automatically **before** your
  method runs (because of `[ApiController]`). If they fail, your method is **not called** and a
  **400 Bad Request** is returned.

### 5.7 HTTP status codes used here

| Code | Name | When |
|---|---|---|
| 200 | OK | Success |
| 400 | Bad Request | The client sent invalid input (e.g. missing `fieldName`) |
| 404 | Not Found | The URL/resource does not exist |
| 500 | Internal Server Error | Something broke on the server (e.g. DB unreachable) |

---

## 6. The layered architecture: Controller → Service → Repository

```
 ┌─────────────┐      ┌─────────────┐      ┌───────────────┐      ┌────────────┐
 │ Controller  │ ───► │  Service    │ ───► │  Repository   │ ───► │ SQL Server │
 │ (HTTP)      │      │ (business)  │      │ (data access) │      │ (database) │
 └─────────────┘      └─────────────┘      └───────────────┘      └────────────┘
```

| Layer | Its ONLY job | Must NOT contain |
|---|---|---|
| **Controller** | Read the request, validate input, call the service, choose the status code, wrap data in `ApiResponseDto` | SQL, business rules |
| **Service** | Business rules: clean input, check permissions, combine several repository calls, caching | HTTP things (`Ok()`, status codes), SQL |
| **Repository** | Run SQL / stored procedures and convert rows to C# objects | HTTP things, business rules |

**Why separate them?**

* Each file stays **small and easy to read**.
* You can change the database code without touching the controller, and vice versa.
* Each layer can be **tested** on its own using fake (mock) versions of the layer below.
* Everyone on the team knows **where** to put new code.

Each layer depends on the **interface** of the next layer (`IHomeService`, `IHomeRepository`),
never on the concrete class.

---

## 7. Full request flow, step by step (getPickList)

The browser/frontend sends:

```
GET http://localhost:5075/api/Home/getPickList?fieldName=userType
```

**Step 1 — Kestrel receives the request.**
Kestrel is the web server started by `app.Run()`.

**Step 2 — Middleware.**
The request goes through `UseExceptionHandler` → `UseHttpsRedirection` → `UseAuthorization`.

**Step 3 — Routing finds the action.**
`/api/Home/getPickList` matches `HomeController.GetPickList`.

**Step 4 — DI creates the objects.**
The DI container creates `HomeRepository` → `HomeService` → `HomeController`,
passing each one into the next one's **constructor** (section 5.2). The constructors store them in
their `private readonly` fields.

**Step 5 — Model binding + validation.**
`fieldName` is filled with `"userType"` from the query string.
`[Required]` and `[StringLength(100)]` are checked.
*If `fieldName` were missing →* the custom `InvalidModelStateResponseFactory` in `Program.cs`
returns **400** `{ "success": false, "message": "Validation failed.", "data": { "fieldName": [...] } }`
and the flow stops here.

**Step 6 — Controller calls the service.**

```csharp
var items = await _homeService.GetPickListAsync(fieldName);
```

**Step 7 — Service applies business rules.**

```csharp
ArgumentException.ThrowIfNullOrWhiteSpace(fieldName);   // safety check
var normalizedFieldName = fieldName.Trim();              // "  userType " → "userType"
return await _homeRepository.GetPickListAsync(normalizedFieldName);
```

**Step 8 — Repository runs the stored procedure.**

```csharp
await using var connection = _dbConnectionFactory.CreateConnection(); // new SqlConnection
var parameters = new DynamicParameters();
parameters.Add("@fieldName", fieldName, DbType.String, size: 100);    // safe SQL parameter
var rows = await connection.QueryAsync<PickListDto>(
    GetPickListMasterSp, parameters, commandType: CommandType.StoredProcedure);
return rows.AsList();
```

This is the C# equivalent of:

```sql
EXEC [dbo].[usp_Get_Picklist_Master] @fieldName = N'userType'
```

Dapper opens the connection, runs the procedure, creates one `PickListDto` per row
(column `id` → property `Id`, `name` → `Name`, `value` → `Value`; matching ignores upper/lower case),
and closes the connection. `await using` then disposes it.

**Step 9 — Back in the controller: build the response.**

```csharp
var message = items.Count > 0 ? "PickList fetched successfully." : $"No pickList items found for '{fieldName}'.";
return Ok(ApiResponseDto<IReadOnlyList<PickListDto>>.Ok(items, message));
```

`Ok(...)` = HTTP **200** with the object as the body.

**Step 10 — JSON response.**
ASP.NET Core converts the object to JSON (property names become camelCase):

```json
{
  "success": true,
  "message": "PickList fetched successfully.",
  "data": [
    { "id": 1, "name": "userType", "value": "Admin" },
    { "id": 2, "name": "userType", "value": "Customer" },
    { "id": 3, "name": "userType", "value": "Manager" }
  ]
}
```

**If anything throws an exception in steps 6–9** (for example the database is down), the code
jumps straight to `GlobalExceptionHandler`, which logs the error and returns a **500** response
in the same `{ success, message, data }` format (section 10).

---

## 8. File-by-file explanation

### 8.1 `Program.cs`

| Code | Meaning |
|---|---|
| `WebApplication.CreateBuilder(args)` | Creates the builder; loads config, logging, DI container |
| `AddJsonFile("secrets.json", optional: true, reloadOnChange: true)` | Adds the secret connection string. `optional` = don't crash if missing; `reloadOnChange` = re-read on edit |
| `AddControllers()` | Enables controllers |
| `.ConfigureApiBehaviorOptions(... InvalidModelStateResponseFactory ...)` | Makes validation errors (400) use our `ApiResponseDto` format instead of the default format |
| `AddExceptionHandler<GlobalExceptionHandler>()` + `AddProblemDetails()` | Registers our global error handler |
| `AddSingleton<IDbConnectionFactory, DbConnectionFactory>()` | One factory for the whole app |
| `AddScoped<IDatabaseTestRepository, DatabaseTestRepository>()` | Repository for the DB test |
| `AddScoped<UserRepository>()` | Registered as a class (user feature not started yet) |
| `AddScoped<IHomeRepository, HomeRepository>()` / `AddScoped<IHomeService, HomeService>()` | The Home feature |
| `AddEndpointsApiExplorer()` + `AddSwaggerGen()` | Swagger documentation |
| `builder.Build()` | Locks registrations, creates the app |
| `app.UseExceptionHandler()` | First middleware: catches all errors |
| `UseSwagger()` / `UseSwaggerUI()` (Development only) | The `/swagger` test page |
| `UseHttpsRedirection()` | Redirects http → https (needs the https profile) |
| `UseAuthorization()` | Enforces `[Authorize]` (no login configured yet) |
| `MapControllers()` | Connects routes to controller actions |
| `app.Run()` | Starts the server |

### 8.2 `Controllers/HomeController.cs`

| Code | Meaning |
|---|---|
| `[ApiController]` | Turns on automatic validation (400), parameter source inference, etc. |
| `[Route("api/[controller]")]` | Base URL `api/Home` |
| `[Produces("application/json")]` | Responses are JSON |
| `class HomeController : ControllerBase` | `ControllerBase` gives `Ok()`, `BadRequest()`, `NotFound()` … (no HTML views) |
| `private readonly IHomeService _homeService;` | Stores the service. **private** = only this class uses it; **readonly** = set once in the constructor |
| Constructor `HomeController(IHomeService homeService)` | DI passes the service; we save it in the field |
| `[HttpGet("getPickList")]` | This method handles `GET /api/Home/getPickList` |
| `async Task<ActionResult<ApiResponseDto<...>>>` | Async action; `ActionResult<T>` can be `Ok(...)`, `BadRequest(...)` etc. and documents `T` |
| `[FromQuery, Required, StringLength(100)] string fieldName` | Value from the query string; required; max 100 characters (same size as the SP parameter `nvarchar(100)`) |
| `await _homeService.GetPickListAsync(fieldName)` | Calls the business layer |
| `return Ok(ApiResponseDto<...>.Ok(items, message))` | HTTP 200 + standard envelope |

> An **empty list is not an error**: if no rows are found we still return 200 with `"data": []`,
> so a dropdown in the frontend just shows no options.

### 8.3 `Services/Interfaces/IHomeService.cs` and `Services/HomeService.cs`

* `IHomeService` — the contract: one method `GetPickListAsync(string fieldName)`.
* `HomeService` — implements it:
  * constructor receives `IHomeRepository` and stores it in `_homeRepository`;
  * `ArgumentException.ThrowIfNullOrWhiteSpace(fieldName)` — throws an error if the value is
    empty (protection in case the service is called from somewhere without validation);
  * `fieldName.Trim()` — removes spaces at the start/end;
  * calls the repository and returns its result.

The service is small today. When you add rules (e.g. "only admins can see this list",
caching, combining two lists), they go **here**.

### 8.4 `Repositories/Interfaces/IHomeRepository.cs` and `Repositories/HomeRepository.cs`

| Code | Meaning |
|---|---|
| `private const string GetPickListMasterSp = "[dbo].[usp_Get_Picklist_Master]";` | Stored procedure name in one place |
| `private readonly IDbConnectionFactory _dbConnectionFactory;` | Used to create connections |
| `await using var connection = _dbConnectionFactory.CreateConnection();` | New connection; automatically closed and returned to the pool at the end |
| `new DynamicParameters()` | Dapper's container for SQL parameters |
| `parameters.Add("@fieldName", fieldName, DbType.String, size: 100);` | Adds `@fieldName` as `nvarchar(100)`. **Parameters prevent SQL injection** — never build SQL by joining strings |
| `connection.QueryAsync<PickListDto>(sp, parameters, commandType: CommandType.StoredProcedure)` | Runs the SP and maps each row to `PickListDto` |
| `rows.AsList()` | Returns the results as a list |

> **SQL injection** = an attacker puts SQL code inside input, e.g. `userType'; DROP TABLE Users;--`.
> With parameters, SQL Server always treats the value as **data**, never as code.

### 8.5 `Data/IDbConnectionFactory.cs` and `Data/DbConnectionFactory.cs`

* The interface has one method: `DbConnection CreateConnection();`.
* `DbConnectionFactory`:
  * **constructor** reads `ConnectionStrings:DefaultConnection` **once**; if it is missing it throws
    a clear `InvalidOperationException`; otherwise it stores it in `private readonly string _connectionString`;
  * `CreateConnection()` returns `new SqlConnection(_connectionString)` — **not opened yet**.

**Why a factory?** The connection string lives in **one** place. Repositories just say
"give me a connection". Creating `SqlConnection` objects is cheap because SqlClient keeps a
**connection pool** of real network connections and reuses them.

### 8.6 `Dtos/ApiResponseDto.cs` and `Dtos/PickListDto.cs`

See section 9 for `ApiResponseDto`.

`PickListDto` matches the stored procedure's result columns:

| SQL column | SQL type | C# property |
|---|---|---|
| `id` | `int NOT NULL` | `int Id` |
| `name` | `varchar(50) NULL` | `string? Name` |
| `value` | `varchar(50) NULL` | `string? Value` |

**DTO = Data Transfer Object**: a simple class with only properties, used to move data between
layers and over HTTP. No logic inside.

### 8.7 `Middleware/GlobalExceptionHandler.cs`

See section 10.

### 8.8 `Controllers/DatabaseTestController.cs` + `Repositories/DatabaseTestRepository.cs`

`GET /api/DatabaseTest/TestConnection` → repository opens a connection and runs `SELECT 1`.
If it works → 200 `"DATABASE CONNECTED SUCCESSFULLY!"`. If not → exception → 500 from the global handler.
(This controller calls the repository directly because a connection test has no business logic.)

### 8.9 Configuration files

| File | Purpose |
|---|---|
| `backend.csproj` | Target framework `net8.0`, `Nullable` and `ImplicitUsings` on, NuGet packages (Dapper, SqlClient, Swashbuckle) |
| `appsettings.json` | Logging levels, `AllowedHosts` |
| `appsettings.Development.json` | Overrides for Development |
| `secrets.json` | Connection string — **never commit it** (it is in `.gitignore`) |
| `Properties/launchSettings.json` | Local ports (`http`: 5075, `https`: 7170) and `ASPNETCORE_ENVIRONMENT=Development` |
| `backend.http` | Example requests you can send from the editor |

---

## 9. The standard response format (ApiResponseDto)

**Every** endpoint returns the same shape, so the frontend can always do the same thing:

```json
{ "success": true | false, "message": "text", "data": <anything or null> }
```

```csharp
public class ApiResponseDto<T>
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }

    public static ApiResponseDto<T> Ok(T? data, string message = "Request completed successfully.") =>
        new() { Success = true, Message = message, Data = data };

    public static ApiResponseDto<T> Fail(string message, T? data = default) =>
        new() { Success = false, Message = message, Data = data };
}
```

* `<T>` is the type of `Data` (section 4.12). It lets Swagger show the exact shape of `data`.
* `Ok(...)` and `Fail(...)` are **static helper methods**, so you write one line instead of four.
* `new() { ... }` creates an object and sets its properties (**object initializer**).
  The type after `new` is taken from the return type.
* `T? data = default` — optional parameter; `default` means `null` for reference types.

Usage examples:

```csharp
return Ok(ApiResponseDto<IReadOnlyList<PickListDto>>.Ok(items, "PickList fetched successfully."));
return NotFound(ApiResponseDto<PickListDto>.Fail("PickList item not found."));
return Ok(ApiResponseDto<object>.Ok(null, "Deleted successfully."));
```

Note the **two different `Ok`s**: the outer `Ok(...)` is the controller method that sets
HTTP status 200; the inner `ApiResponseDto<...>.Ok(...)` builds the JSON body.

---

## 10. Error handling

There are **two** kinds of errors and both return the standard format:

### 10.1 Validation errors → 400

Handled in `Program.cs` by `InvalidModelStateResponseFactory`. It collects each invalid field
and its messages:

```json
{ "success": false, "message": "Validation failed.", "data": { "fieldName": ["The fieldName field is required."] } }
```

### 10.2 Unexpected errors (exceptions) → 500

Handled by `GlobalExceptionHandler`:

1. **Logs** the full error with `_logger.LogError(...)` (visible in the console where the app runs).
2. Chooses a message: the **real** error text in Development (helps you debug); a **generic** text
   in Production (never show SQL/server details to users — that is a security risk).
3. Sets status **500** and writes
   `{ "success": false, "message": "...", "data": { "traceId": "..." } }`.
   The `traceId` lets you find the matching log entry.

**Because of this, you do NOT need `try/catch` in every controller action.** Just let exceptions
happen; the handler deals with them. Use `try/catch` only when you want to *handle* a specific
error differently (for example, turn a duplicate-key error into a 409 Conflict).

---

## 11. CancellationToken: why it is not used (yet)

A `CancellationToken` is a "stop" signal. ASP.NET Core gives one to each request; it fires if
the client disconnects (closes the tab, cancels the call). If you pass it down to Dapper, the
SQL query is cancelled too.

| | With a token | Without a token (current choice) |
|---|---|---|
| Code | Extra parameter in every method of every layer | Simpler |
| Client leaves early | Query is cancelled → DB time and connection saved | Query finishes, result is thrown away |
| Errors | You must handle `OperationCanceledException` | Nothing extra |
| Write operations | Cancelling halfway can leave partial data unless you use a transaction | Always completes |

**Rule of thumb:** for small, fast queries (like this pickList) it is fine to skip it. Add it for
slow reports, searches, exports, or very frequently called endpoints.

How to add it later: add `CancellationToken cancellationToken` as the last parameter of the
controller action (ASP.NET fills it automatically), pass it through the service and repository
methods, and give it to Dapper with `new CommandDefinition(sql, parameters, commandType: ..., cancellationToken: cancellationToken)`.

---

## 12. How to add a new CRUD operation yourself

Example: **insert a new pickList item** using a stored procedure
`[dbo].[usp_Insert_Picklist_Master] @name, @value` that returns the new `id`.
(Change the names to match your real stored procedure.)

Follow the same order every time: **DTO → Repository → Service → Controller → Program.cs → test.**

### Step 1 — DTO for the input (`Dtos/CreatePickListDto.cs`)

```csharp
using System.ComponentModel.DataAnnotations;

namespace backend.Dtos;

public class CreatePickListDto
{
    [Required, StringLength(50)]       // name column is varchar(50)
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Value { get; set; } = string.Empty;
}
```

Why a separate DTO? The client must not send `Id` (the database generates it). Separate input
DTOs control exactly what the client may send.

### Step 2 — Repository

Add to `IHomeRepository`:

```csharp
Task<int> CreatePickListAsync(CreatePickListDto dto);
```

Add to `HomeRepository`:

```csharp
private const string InsertPickListMasterSp = "[dbo].[usp_Insert_Picklist_Master]";

public async Task<int> CreatePickListAsync(CreatePickListDto dto)
{
    await using var connection = _dbConnectionFactory.CreateConnection();

    var parameters = new DynamicParameters();
    parameters.Add("@name", dto.Name, DbType.AnsiString, size: 50);   // varchar → AnsiString
    parameters.Add("@value", dto.Value, DbType.AnsiString, size: 50);

    // ExecuteScalarAsync = run and return the first column of the first row (the new id)
    return await connection.ExecuteScalarAsync<int>(
        InsertPickListMasterSp, parameters, commandType: CommandType.StoredProcedure);
}
```

Which Dapper method to use:

| Situation | Dapper method |
|---|---|
| Many rows | `QueryAsync<T>` |
| One row or none | `QuerySingleOrDefaultAsync<T>` |
| One value (new id, count) | `ExecuteScalarAsync<T>` |
| Insert/update/delete, need "rows affected" | `ExecuteAsync` |

`DbType.String` = `nvarchar`, `DbType.AnsiString` = `varchar`. Match your SP parameter types.

### Step 3 — Service

Add to `IHomeService`:

```csharp
Task<int> CreatePickListAsync(CreatePickListDto dto);
```

Add to `HomeService`:

```csharp
public async Task<int> CreatePickListAsync(CreatePickListDto dto)
{
    dto.Name = dto.Name.Trim();      // business rule: clean the input
    dto.Value = dto.Value.Trim();
    return await _homeRepository.CreatePickListAsync(dto);
}
```

### Step 4 — Controller

Add to `HomeController`:

```csharp
[HttpPost("createPickList")]
public async Task<ActionResult<ApiResponseDto<int>>> CreatePickList([FromBody] CreatePickListDto dto)
{
    var newId = await _homeService.CreatePickListAsync(dto);
    return Ok(ApiResponseDto<int>.Ok(newId, "PickList item created successfully."));
}
```

`[FromBody]` = read the JSON body of the request into `dto`. The `[Required]`/`[StringLength]`
rules on the DTO are validated automatically.

### Step 5 — Program.cs

Nothing to add here because `IHomeRepository` and `IHomeService` are already registered.
**For a brand-new feature** (e.g. Product) you would create new interfaces/classes and add:

```csharp
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IProductService, ProductService>();
```

### Step 6 — Test

Add to `backend.http`:

```http
POST {{backend_HostAddress}}/api/Home/createPickList
Content-Type: application/json

{ "name": "userType", "value": "Supervisor" }

###
```

Run the app and send the request (or use Swagger).

### Checklist for every new endpoint

- [ ] DTO(s) created, with validation attributes for input
- [ ] Method added to the **repository interface** and **repository class**
- [ ] Method added to the **service interface** and **service class**
- [ ] Action added to the **controller**, returning `ApiResponseDto<T>`
- [ ] New interfaces registered in `Program.cs` (only for new classes)
- [ ] SQL uses **parameters**, never string concatenation
- [ ] Every method is `async` and every call is `await`ed
- [ ] Tested in Swagger or `backend.http`

---

## 13. Common mistakes and how to fix them

| Symptom | Cause | Fix |
|---|---|---|
| `Unable to resolve service for type 'IXxx'` | Class not registered in DI | Add `builder.Services.AddScoped<IXxx, Xxx>();` in `Program.cs` |
| 404 Not Found | Wrong URL, or missing `[Route]` / `[HttpGet]` / `[ApiController]` | Check the route attributes and the URL |
| `Database connection string 'DefaultConnection' not found.` | `secrets.json` missing or wrong key | Create `secrets.json` (section 2) |
| Build error: file `backend.exe` is being used by another process | The app is still running | Stop it (Ctrl + C) and build again |
| Properties are `null`/`0` in results | SQL column names don't match property names | Rename the property, or alias the column in SQL (`SELECT PickId AS Id`) |
| A warning like "Possible null reference" | Nullable checking | Use `string?` for nullable columns, or check for null |
| Method returns before the DB call finishes | Missing `await` | Add `await` and make the method `async Task` |
| `Failed to determine the https port for redirect` (warning) | Running the `http` profile | Harmless locally; use `--launch-profile https` to remove it |

---

## 14. Glossary

| Term | Simple meaning |
|---|---|
| **API** | A program other programs talk to over HTTP |
| **Endpoint** | One URL + HTTP method (e.g. `GET /api/Home/getPickList`) |
| **Action** | A controller method that handles an endpoint |
| **HTTP method** | GET (read), POST (create), PUT (update), DELETE (delete) |
| **Query string** | The `?key=value` part of a URL |
| **Request body** | JSON data sent with POST/PUT |
| **JSON** | Text format for data: `{ "name": "value" }` |
| **Class / object** | Blueprint / a thing built from the blueprint |
| **Interface** | A contract: method names without code |
| **Constructor** | Method that runs once when an object is created |
| **Field** | A variable that belongs to an object |
| **Property** | A field-like member with `get`/`set` |
| **private / public** | Visible only inside the class / visible everywhere |
| **readonly** | Can be set only in the constructor |
| **const** | Fixed value, never changes |
| **static** | Belongs to the class, not to an object |
| **sealed** | Cannot be inherited |
| **Generic `<T>`** | A type placeholder filled in when used |
| **async / await / Task** | Non-blocking waiting for slow work (DB, network) |
| **Dependency Injection (DI)** | The framework creates objects and passes in what they need |
| **Singleton / Scoped / Transient** | One per app / one per request / new every time |
| **Middleware** | A step every request passes through |
| **DTO** | Simple class that only carries data |
| **Repository** | Class that talks to the database |
| **Service** | Class that holds business rules |
| **Stored procedure (SP)** | A saved SQL program in the database, run with `EXEC` |
| **Dapper** | Library that runs SQL and maps rows to C# objects |
| **Connection pool** | Reused database connections kept open by SqlClient for speed |
| **SQL injection** | An attack using SQL code inside user input — prevented by parameters |
| **Swagger / OpenAPI** | Automatic API documentation and test page |

---

## 15. Self-check questions

Try to answer these without looking. If you can't, re-read the section in brackets.

1. What is the difference between `HomeService` and `IHomeService`? Why does the controller use `IHomeService`? *(4.4, 6)*
2. Who calls the constructor of `HomeController`, and where does the `IHomeService` argument come from? *(4.8, 5.2)*
3. Why is `_homeService` both `private` and `readonly`? *(4.5, 4.6)*
4. What happens if you delete `builder.Services.AddScoped<IHomeService, HomeService>();`? *(5.2, 13)*
5. Why is `DbConnectionFactory` a Singleton but `HomeRepository` Scoped? *(5.3)*
6. What does `await using var connection = ...` do, and what happens if you forget it? *(4.18)*
7. Why do we use `parameters.Add("@fieldName", ...)` instead of building the SQL string ourselves? *(8.4)*
8. What does the client receive when `fieldName` is missing? Which code produces it? *(7 step 5, 10.1)*
9. What does the client receive if the database is down? Where is that produced? *(10.2)*
10. Why is there no `try/catch` in `HomeController`? *(10.2)*
11. In which layer would you put a rule like "only return active items"? *(6)*
12. List the 6 steps to add a new endpoint. *(12)*

When you can answer all twelve, you understand this project without AI help.
