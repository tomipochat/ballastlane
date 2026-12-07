# Generative AI: Task Management API

**Tool:** Claude Code (agentic CLI) · **Language:** C# / ASP.NET Core (.NET 11), the same stack as
this repository.

---

## 1. The prompt

I don't ask for "a task API" in one line. A good prompt reads like a ticket: it states the
context, the contract, the constraints, and **how the work will be checked**. The more of the
definition of done I write down up front, the less I have to fix afterwards.

```text
Build a RESTful Task Management API in C# on .NET 11 (ASP.NET Core, attribute-routed controllers).

## Domain
- Task: Id (Guid v7), Title, Description, Status, DueDate, UserId (owner), CreatedAt, UpdatedAt.
- Status is an enum: Todo, InProgress, Done. Serialize enums as strings.
- DueDate is a calendar date (DateOnly), JSON name "due_date" as in the spec; other fields camelCase.
- Assume a User model exists (Id, Username). Users authenticate with JWT bearer tokens;
  the user id is in the "sub" claim.

## Endpoints (all require auth; a user only ever sees and changes THEIR OWN tasks)
- GET    /api/tasks?status=&dueBefore=&page=&pageSize=  -> 200 paged list
- GET    /api/tasks/{id}                                 -> 200 | 404
- POST   /api/tasks                                      -> 201 + Location | 400
- PUT    /api/tasks/{id}                                 -> 200 | 400 | 404
- DELETE /api/tasks/{id}                                 -> 204 | 404
Another user's task must return 404 (not 403) so ids can't be probed.

## Rules
- Title required, trimmed, 1-200 chars. Description optional, max 2000.
- DueDate optional; when creating it can't be in the past (use an injected TimeProvider, UTC).
- Status transitions: Done -> Todo is allowed (reopen); everything else is free.
- pageSize 1-100, default 20.

## Architecture & constraints
- Clean Architecture: Domain / Application (services, validation, ports) / Infrastructure / Api.
- NO Entity Framework, Dapper or MediatR: data access is ADO.NET with parameterized SQL (SQLite).
- Expected failures are returned as Result<T>, not thrown; map them to RFC 9457 ProblemDetails.
- No secrets in code; read the JWT key from configuration and fail at startup if it's missing.

## Process
- Work test-first: write failing xUnit tests for each rule before the implementation.
- Include WebApplicationFactory tests proving: 401 without token, 404 for another user's task,
  400 with field errors, 201 + Location on create.
- Run `dotnet build` (warnings as errors) and `dotnet test` and show me the output.
- List any assumptions you made instead of silently guessing.
```

What each part is for:

- **"Their own tasks / 404 not 403"** is the most important line. Without it, generated CRUD
  code almost always lets any authenticated user read anyone's task (an IDOR, insecure direct
  object reference).
- **Explicit status codes and error format** stop the model from inventing its own error envelope.
- **Constraints like "no EF"** need to be stated, because EF Core is the model's default.
- **"Run the build and tests and show me"**: an agentic tool can do that, so I make it part of the task.

---

## 2. Output (representative sample)

The **first pass** looked like this (trimmed). It compiles and "works", which is exactly why it
needs review:

```csharp
[ApiController]
[Route("api/[controller]")]
public class TasksController : ControllerBase
{
    private readonly ITaskService _service;
    public TasksController(ITaskService service) => _service = service;

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var task = await _service.GetAsync(id);              // ❶ no owner check
        if (task == null) return NotFound();
        return Ok(task);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateTaskRequest request)
    {
        var task = await _service.CreateAsync(request, User.Identity!.Name!);   // ❷ username, not id
        return Ok(task);                                     // ❸ 200 instead of 201 + Location
    }
}

public class TaskRepository : ITaskRepository
{
    public async Task<IEnumerable<TaskItem>> SearchAsync(string status)
    {
        using var conn = new SqliteConnection(_connectionString);
        var sql = $"SELECT * FROM Tasks WHERE Status = '{status}'";   // ❹ SQL injection
        // ...
    }
}

public record CreateTaskRequest(
    [Required] string Title,
    string? Description,
    string Status,                                            // ❺ free-text status
    DateTime DueDate);                                        // ❻ DateTime, not a date; no past-date rule
```

After review and a second iteration, the important parts read like this:

```csharp
[Authorize]
[Route("api/tasks")]
public sealed class TasksController(ITaskService tasks) : ApiControllerBase
{
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TaskDto>> Get(Guid id, CancellationToken ct)
    {
        var result = await tasks.GetAsync(CurrentUserId, id, ct);    // owner-scoped
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error);
    }

    [HttpPost]
    public async Task<ActionResult<TaskDto>> Create(CreateTaskRequest request, CancellationToken ct)
    {
        var result = await tasks.CreateAsync(CurrentUserId, request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { id = result.Value.Id }, result.Value)
            : Problem(result.Error);
    }

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
}

// Repository: ownership enforced in SQL too, and every value is a parameter.
const string Sql = "SELECT ... FROM Tasks WHERE Id = @id AND UserId = @userId";
command.Parameters.AddWithValue("@id", id.ToString());
command.Parameters.AddWithValue("@userId", userId.ToString());

// Service: rules live in the Application layer and are covered by unit tests.
if (request.DueDate is { } due && due < DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime))
    errors.Add("due_date", "Due date can't be in the past.");
```

---

## 3. How I validated the AI's suggestions

I treat generated code like a pull request from a fast junior colleague who has never seen
the codebase: **useful, but unverified until proven**.

1. **Tests decide, not my impression.** I write (or approve) the tests that encode the
   requirements *before* reading the implementation, then run them. Especially the negative
   ones: no token → 401, someone else's task → 404, bad input → 400 with field names.
2. **Read every line of the diff**, focusing on the usual weak spots of generated code:
   authorization and ownership, string-built SQL, error handling and status codes, time zones,
   nullability, and secrets.
3. **Build with warnings as errors and analyzers on.** That flags null-reference risks,
   culture-sensitive parsing, and similar problems cheaply.
4. **Run the real thing.** Call the API (`.http` file / Scalar), and for UI work drive it in a
   browser and watch the console. Generated code often passes unit tests and still breaks
   when it's actually wired together.
5. **Check versions and APIs against reality.** Models trail the newest SDKs, so I confirm a
   package or API exists in the version I'm actually using rather than trusting memory.

## 4. What I corrected in the output above

| # | Problem in first pass | Fix |
| --- | --- | --- |
| ❶ | Any authenticated user could read, update or delete any task (IDOR) | Every service and repository method takes `userId`; SQL filters `AND UserId = @userId`; another user's task returns **404**; integration test with two users |
| ❷ | Owner taken from `Identity.Name` (username, which can change) | Owner is the immutable `sub` claim (user id); `MapInboundClaims = false` so `sub` isn't renamed |
| ❸ | `200 OK` on create | `201 Created` with a `Location` header via `CreatedAtAction` |
| ❹ | Interpolated SQL → injection | Parameterized commands everywhere; status parsed into the enum *before* reaching SQL |
| ❺ | Free-text status | `enum TaskStatus` serialized as strings; invalid values → 400 |
| ❻ | `DateTime` due date with no rule | `DateOnly` (a due date has no time zone); "not in the past" checked with an injected `TimeProvider`, so tests are deterministic |
| – | Validation split between `[Required]` attributes and the service, giving two different 400 shapes | All rules in the Application validator; implicit `[Required]` disabled; one ProblemDetails format |
| – | Unbounded `GET /api/tasks` | Paging with `pageSize` capped at 100 |
| – | JWT key hard-coded in `Program.cs` | Read from configuration, validated at startup (≥ 32 bytes) |

## 5. Edge cases, authentication and validation

- **Authentication:** JWT bearer with issuer, audience, lifetime and algorithm validated (HS256
  pinned, 30 s clock skew). The controller has `[Authorize]`; tests cover a missing token and a
  tampered token.
- **Authorization:** ownership is checked in the service *and* the SQL `WHERE` clause (defense in
  depth). Not-found and not-yours look identical (404).
- **Validation:** title trimmed and length-checked, whitespace-only rejected, description length,
  enum membership, due date not in the past on create (but allowed to stay past-due on update,
  otherwise you couldn't edit an overdue task), `pageSize` limits, malformed GUIDs in routes
  (`{id:guid}` → 404 instead of 500), and malformed JSON → 400.
- **Edge cases:** deleting twice → second call 404; concurrent duplicate requests; an empty list
  returns `[]` and not 404; UTC everywhere for "today"; very long strings; and a user whose account
  was deleted while their token is still valid.

---

## 6. How GenAI was used to build *this* repository

This project itself was built with **Claude Code** as a pair programmer, following the process
above. I set the requirements, architecture and rules; the tool drafted code and tests; and
nothing was accepted until it compiled with warnings as errors, the tests passed, and the
behavior was verified against the running app. Real corrections from this build:

- **Tooling drift.** The first test run failed because, on the .NET 10+ SDK, `dotnet test` requires
  opting into Microsoft.Testing.Platform for xUnit v3. Explicit references to `Microsoft.Extensions.*`
  packages were also rejected (NU1510) as redundant. Both came from assumptions based on older SDKs
  and were fixed by checking the actual SDK behavior.
- **A real UI bug found by running the app.** The "Test evaluation" dialog used `(ngSubmit)` on a
  plain `<form>` with no `FormGroup` directive, so Angular never emitted the event and the
  browser did a native submit instead. Unit tests didn't catch it; a scripted browser walkthrough
  did. Fixed by handling `submit` and calling `preventDefault()`.
- **Assertions that were too loose.** An OpenAPI test checked that the Flags document *didn't
  contain the text* `/api/auth/login`. That failed because a security-scheme description
  legitimately mentions it. The test now asserts on the document's `paths` keys, which is what
  was actually meant.
- **Analyzer noise vs. real issues.** An xUnit analyzer (xUnit1051) flagged NSubstitute verification
  calls. It's a false positive, so it was suppressed project-wide *with a comment saying why*, not
  silenced inline without explanation.
- **Performance budget.** The first production build exceeded Angular's 500 kB initial-bundle
  budget; lazy-loading the authenticated shell brought it to 470 kB.

The takeaway: GenAI speeds up the typing, but correctness still comes from clear requirements,
tests written from those requirements, and actually running the software.
