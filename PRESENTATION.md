# Presentation: Feature Flags

## 1. User story

> **As a** developer on a product team,
> **I want to** create feature flags per environment, turn them on or off, and roll them out to a
> percentage of users,
> **so that** I can ship code dark and release it gradually and safely, without redeploying.

### Acceptance criteria

1. I can **create an account** and **sign in**; only signed-in users can manage flags.
2. I can **create** a flag with a key, name, optional description, environment, on/off state and rollout %.
3. I can **list** flags, **filter** by environment and **search** by key or name.
4. I can **edit** a flag's name, description, state and rollout, but not its key or environment
   (client apps depend on those).
5. I can **delete** a flag after confirming.
6. A key is **unique within an environment** and must be **kebab-case**.
7. **Safety:** a flag **can't be turned on in Production unless it is already on in Staging**, and an
   **enabled Production flag can't be deleted**.
8. A client application can ask, **without a user token**, whether a flag is on for a given user,
   and **that user always gets the same answer** for a given rollout %.
9. Invalid input shows a clear message next to the field that needs fixing.

## 2. How I approached it

### Choosing the problem
I wanted a topic that is **technical** and has **real business rules**. With plain CRUD (a todo
list), the "business logic layer" ends up empty. Feature flags give natural rules (key format,
uniqueness per environment, promotion through environments, sticky percentage bucketing),
and those rules give TDD something meaningful to drive.

### Reading the constraints first
Before writing code I turned every line of the brief into a checklist, because they said every
detail matters:

| Requirement | How it's met |
| --- | --- |
| ASP.NET MVC + Web API | Attribute-routed **controllers** (not minimal APIs) |
| No EF / Dapper / Mediator | **ADO.NET** (`Microsoft.Data.Sqlite`) and plain application services |
| Data table + users table, PK + ≥ 2 fields | `FeatureFlags` (9 columns) and `Users` (5 columns), GUID PKs |
| CRUD API with proper verbs and return values | GET/POST/PUT/DELETE → 200/201+Location/204, ProblemDetails on errors |
| Second API: user creation, login, authorized and non-authorized endpoints | Identity API: `register` and `login` (public), `users/me` (JWT); also public `evaluate` and `health` |
| Data layer / business layer independent of data and API | Clean Architecture; Application defines ports, Infrastructure implements them |
| Unit tests for data, business and API | One test project per layer (180 tests) plus 61 frontend tests |
| Frontend with CRUD, responsive, structured | Angular 22 + Material 3, store/container/presentational split |
| Seeded data and credentials | `demo` / `Demo1234!` and 10 sample flags, created on first run |
| No symlinks; GENAI.md at root | Checked (`git ls-files -s` shows no mode `120000`) |

### Choosing the database
I chose **SQLite**. A reviewer clones the repo and runs it, with no Docker or SQL Server install
and no connection strings to edit. It's still real SQL: `CHECK` constraints, a composite unique
index, `COLLATE NOCASE` for case-insensitive usernames, and parameterized queries throughout.
Because the repositories sit behind Application interfaces, moving to SQL Server or Postgres
only touches Infrastructure.

### Building inside-out, test-first
I built the backend from the center outwards, and every layer followed the same loop (it's
visible in `git log`):

1. **Red:** write the tests plus stubs that compile but throw `NotImplementedException`, run them,
   see them fail, and commit.
2. **Green:** implement until everything passes, then commit.

Order: **Domain** (entities and the rollout algorithm) → **Application** (validation and rules,
with mocked ports) → **Infrastructure** (repositories tested against a real in-memory SQLite) →
**API** (controller unit tests plus full HTTP tests with `WebApplicationFactory`). Doing it in
this order meant every layer was built on one that was already proven.

### Decisions worth discussing

- **Result pattern.** Use cases return `Result<T>` with a typed `Error`
  (Validation / NotFound / Conflict / BusinessRule / Unauthorized). The controller base class
  is the *only* place that maps these to HTTP (400 / 404 / 409 / 422 / 401) and builds RFC 9457
  problem details with a machine-readable `code`. The frontend relies on that `code` and the
  `errors` dictionary to put messages next to the right field.
- **Where validation lives.** User-facing validation is in Application, which the brief asks
  for. The domain entity still guards its invariants (a rollout of 150 throws), but those guards
  are for programming errors, not for users. I turned off MVC's implicit `[Required]` so there's
  exactly one validation source and one 400 shape. The Angular forms repeat the rules only to
  give instant feedback.
- **Sticky rollouts.** `string.GetHashCode()` is randomized per process, so it can't be used.
  The bucket is `SHA-256("flagKey:subject") mod 100`. It's deterministic across servers, roughly
  uniform (there's a test checking 25% ± 2% over 10k subjects), and it depends on the flag key,
  so being in the first 10% of one flag doesn't put you in the first 10% of every flag.
- **Promotion rule only on the transition.** The Staging check runs when a Production flag goes
  from *off to on*. Editing the description of a flag that is already live doesn't fail just
  because someone later turned Staging off.
- **Security basics.** PBKDF2-SHA256 with 600k iterations (current OWASP guidance), a per-user
  salt, and constant-time comparison. The iteration count is stored in the hash so it can be
  raised later. Login returns the same error for an unknown user and a wrong password.
  JWT validation pins the algorithm and issuer/audience, uses a short clock skew, and the app
  refuses to start without a 32-byte key. Auth endpoints are rate limited. On the frontend, the
  return URL after login is checked so it can't become an open redirect.
- **Frontend structure.** Lazy-loaded routes. `core/` holds cross-cutting concerns (auth service,
  functional interceptor, guards, error mapping, layout). Each `features/*` folder owns its
  pages. The flags page provides its own `FlagsStore` (signals plus a `switchMap` reload stream,
  so a slow, stale response can't overwrite a newer one). `FlagRow` is purely presentational.
  The toggle switch only moves once the API confirms, so a rejected change (the promotion rule)
  never leaves it looking "on".

### Verifying it really works
Beyond the automated tests, I drove the running app in a real (headless) browser: the login
redirect, a wrong password, the demo login, toggling Production (rule rejected, switch stays
off), client-side and server-side validation, create / edit / evaluate / delete, filters and
search, register + auto-login + logout, the mobile layout (no horizontal overflow), and dark
mode. The browser console had no Angular warnings or app errors. The only error lines were the
browser's own network messages for the 401/409/422 responses I triggered on purpose. That pass
found one real bug, in the evaluate dialog's form submission, which I fixed (details in GENAI.md).

## 3. Demo script (about 5 minutes)

1. `dotnet run` the API, open **/scalar**: two documents (Flags API, Identity API); lock icons only on protected endpoints.
2. Call `GET /api/flags` without a token → **401**. Call `GET /api/flags/evaluate/new-checkout?environment=Production&subject=user-42` → public **200**.
3. Open the web app → redirected to **login** → sign in with **demo**.
4. Filter **Production**, search **"check"**.
5. Toggle **legacy-reports** in Production → the **422** promotion rule appears in a snackbar, and the switch stays off.
6. **New flag** → type `Bad Key` (instant validation) → `dark-mode` in Development (**409** from the server) → create a valid one.
7. **Edit** it (key and environment locked) → **Test evaluation** with a few subjects → **Delete** with confirmation.
8. **Register** a new user → signed in automatically → the user menu shows their email → **Sign out**.
9. Resize to mobile width to show the responsive layout.
10. `git log --oneline` to show the red/green commits; `dotnet test` (180 passing) and `npm test` (61 passing).

## 4. What I'd do next

Versioned migrations; roles and ownership (who may edit Production); an audit log of flag
changes; optimistic concurrency with ETags; mapping the rare unique-index race to a 409; refresh
tokens with httpOnly cookies; and an SDK-friendly bulk evaluation endpoint with caching.
