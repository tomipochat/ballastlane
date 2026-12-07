# Feature Flags

A small feature-flag manager: create flags per environment (Development → Staging → Production),
roll them out to a percentage of users, and let client applications ask "is this flag on for
this user?". Built with **.NET 11 / ASP.NET Core (MVC controllers)**, **ADO.NET + SQLite** (no
EF, Dapper or MediatR), **Clean Architecture**, **TDD**, and an **Angular 22** frontend.

| Document | What's in it |
| --- | --- |
| [PRESENTATION.md](PRESENTATION.md) | User story, thought process, design decisions, demo script |
| [GENAI.md](GENAI.md) | Answer to the Generative AI question |
| This README | Setup, architecture, API, testing |

---

## Quick start

**Prerequisites:** [.NET SDK 11.0.100+](https://dotnet.microsoft.com/download) and
[Node.js 22.22+ or 24.15+](https://nodejs.org) (required by Angular 22). Nothing else: the
database is a SQLite file that is created and seeded on first run.

```bash
# 1. API  →  http://localhost:5080   (interactive docs at http://localhost:5080/scalar)
cd backend/src/FeatureFlags.Api
dotnet run

# 2. Web  →  http://localhost:4200   (in a second terminal; proxies /api to the API)
cd frontend
npm install
npm start
```

### Demo credentials

| Username | Password |
| --- | --- |
| `demo` | `Demo1234!` |

The login page also has a **"Use it"** button that signs in with this account. Ten sample flags
are seeded across the three environments. To reset the data, stop the API and delete
`backend/src/FeatureFlags.Api/featureflags.db`.

### Running the tests

```bash
cd backend && dotnet test                       # 180 tests: domain, application, infrastructure, API
cd frontend && npm run test:ci                 # 60 tests (Vitest), runs once and exits
```

> **Stop the API before running `dotnet test`.** The test build recompiles the Api project into
> the same `bin` folder, and on Windows a running API locks those DLLs (`MSB3027: Could not copy
> … The file is locked by: "FeatureFlags.Api"`). The tests don't need the API running: they
> start their own in-memory instance.

---

## What it does

- **Flags CRUD:** create, list (filter by environment, search by key/name), edit, enable/disable, delete.
- **Percentage rollouts:** a flag at 25% is on for a stable 25% of subjects. The bucket comes
  from a SHA-256 hash of `flagKey:subjectId`, so a user always gets the same answer on every
  server, and different flags pick different users.
- **Public evaluation endpoint** for client apps: `GET /api/flags/evaluate/{key}?environment=…&subject=…`.
- **Accounts:** register, log in (JWT), and see the current user. Passwords are hashed with PBKDF2.
- **UI:** styled to match ballastlane.com's visual language: Space Grotesk headlines with a blue
  accent, IBM Plex Mono labels and `[01]` indices, orange calls to action, blue-header "spec
  cards", hairline-bordered lists, and a Light/Dark switch. It's built by overriding Angular
  Material's system tokens in one place (`src/styles.scss`), so every component follows the theme.
  The browser-tab icon is Ballast Lane's favicon, used only for this interview exercise; the logo
  is Ballast Lane's trademark.

### Business rules (Application layer)

| Rule | Result if broken |
| --- | --- |
| Key is kebab-case, 3–64 chars (`new-checkout`) | 400 with field errors |
| Name required (≤ 100), description ≤ 500, rollout 0–100, environment valid | 400 with field errors |
| Key is unique **per environment** | 409 Conflict |
| Key and environment are **immutable** after creation | Not part of the update contract |
| **Promotion rule:** a flag can only be *enabled* in Production if the same key is enabled in Staging | 422 Unprocessable Entity |
| An **enabled Production flag cannot be deleted**; it must be disabled first | 422 Unprocessable Entity |
| Username 3–32 chars `[A-Za-z0-9._-]`, unique (case-insensitive); valid unique email; password 8–128 chars with a letter and a digit | 400 / 409 |
| Login failures never reveal whether the username exists | 401, same message for both cases |

---

## Architecture

```
                 ┌───────────────────────────────────────────┐
                 │  FeatureFlags.Api (ASP.NET Core MVC)      │  controllers, JWT bearer,
                 │  composition root                         │  ProblemDetails, OpenAPI, rate limiting
                 └──────────────┬──────────────┬─────────────┘
                                │              │
                                ▼              ▼
┌──────────────────────────────────────┐   ┌─────────────────────────────────────┐
│  FeatureFlags.Application            │◄──│  FeatureFlags.Infrastructure        │
│  use cases (services), validation,   │   │  ADO.NET + SQLite repositories,     │
│  business rules, Result/Error,       │   │  schema + seed, PBKDF2 hasher,      │
│  ports: IFeatureFlagRepository,      │   │  JWT token service                  │
│  IUserRepository, IPasswordHasher,   │   │  (implements Application ports)     │
│  ITokenService                       │   └─────────────────────────────────────┘
└──────────────────┬───────────────────┘
                   ▼
┌──────────────────────────────────────┐
│  FeatureFlags.Domain                 │  entities (FeatureFlag, User), invariants,
│  no dependencies                     │  FlagEvaluator (sticky percentage rollout)
└──────────────────────────────────────┘
```

**Dependency rule:** arrows point inward. Domain depends on nothing. Application depends only on
Domain and defines the interfaces (ports) it needs. Infrastructure implements those ports. The
Api project is the composition root that wires everything together, and it's the only place
that knows about HTTP. Changing SQLite to SQL Server or Postgres means a new Infrastructure
implementation; Application, Domain and their tests stay untouched.

```
backend/
├── src/
│   ├── FeatureFlags.Domain/          Flags/ (FeatureFlag, FlagEnvironment, FlagEvaluator), Users/
│   ├── FeatureFlags.Application/     Abstractions/ (ports), Common/ (Result, Error), Flags/, Users/
│   ├── FeatureFlags.Infrastructure/  Persistence/ (SQLite, ADO.NET), Security/ (PBKDF2, JWT)
│   └── FeatureFlags.Api/             Controllers/, Setup/ (auth, OpenAPI, rate limiting), Program.cs
└── tests/                            one test project per layer
frontend/src/app/
├── core/       auth (service, interceptor, guards), http (ProblemDetails → UI errors), layout (shell)
├── features/   auth (login, register), flags (api, store, page, row, form & evaluate dialogs)
└── shared/     confirm dialog
```

### Request flow (create a flag)

`FeatureFlagsController.Create` → `FeatureFlagService.CreateAsync` (validate → uniqueness →
promotion rule → build entity) → `FeatureFlagRepository.AddAsync` (parameterized `INSERT`) →
`Result<FeatureFlagDto>` → the controller maps success to **201 + Location** and each
`ErrorType` to a status code with an RFC 9457 `application/problem+json` body (including a
machine-readable `code`).

---

## API

Two APIs live in one host, each with its own OpenAPI document (`/openapi/flags.json`,
`/openapi/identity.json`), and both are browsable in **Scalar** at `/scalar`. A ready-made
request collection is in [`FeatureFlags.Api.http`](backend/src/FeatureFlags.Api/FeatureFlags.Api.http).

### Flags API

| Verb | Route | Auth | Success | Errors |
| --- | --- | --- | --- | --- |
| GET | `/api/flags?environment=&search=` | 🔒 | 200 list | 401 |
| GET | `/api/flags/{id}` | 🔒 | 200 | 401, 404 |
| POST | `/api/flags` | 🔒 | 201 + Location | 400, 401, 409, 422 |
| PUT | `/api/flags/{id}` | 🔒 | 200 | 400, 401, 404, 422 |
| DELETE | `/api/flags/{id}` | 🔒 | 204 | 401, 404, 422 |
| GET | `/api/flags/evaluate/{key}?environment=&subject=` | public | 200 `{ enabled }` | 400, 404 |

### Identity API

| Verb | Route | Auth | Success | Errors |
| --- | --- | --- | --- | --- |
| POST | `/api/auth/register` | public | 201 user | 400, 409, 429 |
| POST | `/api/auth/login` | public | 200 `{ accessToken, expiresAt, user }` | 400, 401, 429 |
| GET | `/api/users/me` | 🔒 | 200 user | 401, 404 |
| GET | `/health` | public | 200 | |

Auth endpoints are rate limited to 10 requests per minute per IP (configurable).

### Data model (SQLite)

```sql
CREATE TABLE Users (
    Id TEXT PRIMARY KEY,                         -- GUID v7
    Username TEXT NOT NULL COLLATE NOCASE UNIQUE,
    Email TEXT NOT NULL COLLATE NOCASE UNIQUE,
    PasswordHash TEXT NOT NULL,                  -- PBKDF2-SHA256$600000$salt$hash
    CreatedAt TEXT NOT NULL);

CREATE TABLE FeatureFlags (
    Id TEXT PRIMARY KEY, Key TEXT NOT NULL, Name TEXT NOT NULL, Description TEXT NULL,
    Environment TEXT NOT NULL CHECK (Environment IN ('Development','Staging','Production')),
    IsEnabled INTEGER NOT NULL CHECK (IsEnabled IN (0,1)),
    RolloutPercentage INTEGER NOT NULL CHECK (RolloutPercentage BETWEEN 0 AND 100),
    CreatedAt TEXT NOT NULL, UpdatedAt TEXT NOT NULL);
CREATE UNIQUE INDEX UX_FeatureFlags_Key_Environment ON FeatureFlags (Key, Environment);
```

Configuration is in `appsettings.json` (`Database`, `Jwt`, `Cors`, `RateLimiting`). The JWT
signing key is intentionally empty there and only set in `appsettings.Development.json`, so a
non-development run fails at startup (options are validated on start) until a real key is
supplied through environment variables or a secret store.

---

## Testing

The backend was built test-first: the git history shows each layer as a **red** commit (tests
plus stubs that throw) followed by a **green** commit (the implementation).

| Project | Kind | What it covers |
| --- | --- | --- |
| `Domain.Tests` | unit | entity invariants; rollout determinism, distribution and independence across flags |
| `Application.Tests` | unit (NSubstitute) | every validation rule and business rule, normalization, timestamps (FakeTimeProvider) |
| `Infrastructure.Tests` | integration against **real SQLite in memory** | SQL round-trips, filters, LIKE escaping, unique and case-insensitive indexes, seeding, PBKDF2, JWT |
| `Api.Tests` | controller unit tests + **WebApplicationFactory** end-to-end | status code mapping, 401s, full CRUD lifecycle, register→login→me, OpenAPI split, rate limiting |

**Backend line coverage: 99.3%** of hand-written code (Domain 100%, Application 100%,
Api 99.5%, Infrastructure 98.2%):

```bash
dotnet test --project tests/FeatureFlags.Application.Tests -- --coverage --coverage-output-format cobertura
```

The frontend tests (Vitest + TestBed) cover the auth service, interceptor and guards, the
ProblemDetails mapping, the API client, the signal store (including stale-response
cancellation and pending state), and the login page, flag row and flag form components.

---

## Key decisions

| Decision | Why |
| --- | --- |
| **SQLite + raw ADO.NET** | Zero setup for reviewers and real SQL (constraints, indexes, collation). Every value is a parameter, and LIKE wildcards in search input are escaped. |
| **Result pattern instead of exceptions** for expected failures | Callers have to handle `NotFound`, `Conflict` and the rest; exceptions stay for real faults. One place (`ApiControllerBase.Problem`) maps errors to HTTP. |
| **No MediatR:** plain application services behind interfaces | Required by the brief, and for this size a service per aggregate is the simplest thing that keeps controllers thin. |
| **Validation only in the Application layer** | MVC's implicit `[Required]` is turned off, so there's a single source of truth and a single 400 shape. The frontend mirrors the rules for UX only. |
| **Domain guards plus Application validation** | Domain constructors reject impossible states (programming errors); Application returns friendly, field-level messages. |
| **`TimeProvider`** injected everywhere | Deterministic tests for timestamps and token expiry. |
| **GUID v7 ids** | Time-ordered, so they index well and can be created without a database round-trip. |
| **One host, two APIs** (separate OpenAPI documents) | Meets "a second API" without the operational cost of two deployables; splitting later only means moving controllers. |
| **JWT in localStorage** | Simple and survives a refresh. Trade-off: exposed to XSS. An httpOnly cookie plus CSRF protection would be the production choice. |
| **Angular: standalone, signals, OnPush, zoneless; page-scoped store; smart/presentational split** | Current Angular idioms; state lives with the page that owns it. |

### Known limitations and next steps

- Schema is created with `CREATE TABLE IF NOT EXISTS`; a real system would use versioned
  migrations (e.g. DbUp).
- A concurrent duplicate insert that slips past the uniqueness check is stopped by the unique
  index, but it surfaces as a 500 instead of a 409.
- No audit trail of who changed which flag, no roles (every user can edit every flag), and no
  refresh tokens.
- No optimistic concurrency (ETag / version column) for simultaneous edits.
