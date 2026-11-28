# Vertical pattern (reference: Contactos)

Every feature ("vertical") in the backend follows the same layering. Contactos is the reference
implementation; copy its shape when migrating another controller.

## Where each piece lives

| Layer | File (Contactos) | Responsibility |
|-------|------------------|----------------|
| Core | `Samaipata.Core/Entities/Contacto.cs` | Entity (no framework code). |
| Core | `Samaipata.Core/Interfaces/IContactoRepository.cs` | Persistence port. Extends `IRepository<T>`; adds only the queries the use cases need. |
| Core | `Samaipata.Core/Interfaces/IUnitOfWork.cs` | Exposes the repository (`Contactos`) and `SaveChangesAsync`. |
| Infrastructure | `Samaipata.Infrastructure/Repositories/ContactoRepository.cs` | EF Core implementation. Inherits `Repository<T>`; owns query shape (filters, ordering, paging). |
| Infrastructure | `Samaipata.Infrastructure/UnitOfWork.cs` | Receives the repository through its constructor. |
| Application | `Samaipata.Application/Commands/ContactoCommands.cs` | MediatR queries/commands as records (`GetContactosQuery`, `CreateContactoCommand`, `DeleteContactoCommand`). |
| Application | `Samaipata.Application/Handlers/ContactoHandlers.cs` | One handler per request plus a static `ContactoMapping`. Business rules (clamping, trimming, soft delete) live here. |
| Application | `Samaipata.Application/DTOs/ContactoDtos.cs` | Response DTOs (the JSON contract). |
| Application | `Samaipata.Application/Validators/CreateContactoCommandValidator.cs` | FluentValidation rules for commands; picked up by `AddSamaipataApplication` and run by `ValidationBehavior`. |
| API | `Samaipata.API/DTOs/ContactoDtos.cs` | Request DTO (HTTP binding contract). DataAnnotations here produce the `[ApiController]` 400 `ValidationProblemDetails`. |
| API | `Samaipata.API/Controllers/ContactosController.cs` | Thin: only `ISender`, routing, `[Authorize]`/rate-limit attributes, and result-to-HTTP mapping. |
| API | `Samaipata.API/Composition/ServiceRegistrationExtensions.cs` | Registers the repository (`AddScoped<IContactoRepository, ContactoRepository>()`). |

Handlers and validators need no registration: `AddSamaipataApplication` scans the Application assembly.

## Rules

- Controllers never inject `ApplicationDbContext`, repositories, `IMapper` or API services.
- Handlers depend on `IUnitOfWork` (or Application ports in `Samaipata.Application/Interfaces`), never on EF.
- Repositories return entities; handlers map entities to DTOs.
- Prefer static mapping methods for new code; AutoMapper stays only where it is already used.
- "Not found" is a handler result (`null`/`false`); the controller turns it into `404`.
- Keep request-level validation where the current HTTP error shape comes from. If the endpoint answered
  `ValidationProblemDetails` before, keep the DataAnnotations on the request DTO and mirror the rules
  in the command validator (same messages). Commands validated only by FluentValidation answer through
  `GlobalExceptionHandler` (`{ "errors": { ... } }`), which is a different shape.

## Naming

- Requests: `Get<Plural>Query`, `Get<Entity>ByIdQuery`, `Create<Entity>Command`, `Update<Entity>Command`,
  `Delete<Entity>Command`; one `<Entity>Commands.cs` file per vertical.
- Handlers: `<Request name without suffix>Handler` in `<Entity>Handlers.cs`.
- Validators: `<Command>Validator`.

## How to test a vertical

1. **Characterize first** (before moving code), over the real pipeline with `SamaipataApiFactory`:
   `Samaipata.Tests/Composition/ContactosEndpointCharacterizationTests.cs`. Cover every route: status
   codes, JSON property names and order, pagination, validation errors (400 shape and messages), 401/403
   per policy, and rate limits. Tokens come from `ITokenService` in the test host.
2. Run them green on the old code, then refactor without changing expected values.
3. **Handler tests** with EF InMemory and the real repository behind a mocked `IUnitOfWork`:
   `Samaipata.Tests/ContactosControllerTests.cs`. Also keep the controller attribute tests and a
   validator parity test (command validator vs request DTO DataAnnotations).
4. Gates: `dotnet build`, `dotnet test --filter "Category!=LiveServer"`, and
   `dotnet ef migrations has-pending-model-changes` (no schema change expected from a vertical move).

## Variants

- **More than not-found:** when a write has several outcomes (validation message, version conflict, dependency
  check, self-delete), the handler returns a small result record or enum
  (`RoadSegmentWriteResult<T>`, `DeleteUbicacionResult`, `DeleteUsuarioOutcome`) and the controller keeps the
  exact HTTP body for each outcome (`ApiError`, plain-text 400, `{ message, currentVersion }` 409).
- **Non-Guid keys / special storage:** `IRoadSegmentRepository` (RN7 geometry, keyed by `ZonaId`) does not extend
  `IRepository<T>`. It owns the PostGIS queries and `TrySaveChangesAsync`, which turns EF concurrency and
  unique-key failures into `false` so handlers never see EF exceptions. Geometry is passed through untouched.
- **Caller identity:** controllers read the caller's email from claims and pass it in the command
  (`User`/`Admin`); handlers never touch `HttpContext`.
- **Callers outside the controller:** when another API service still uses part of the old service (the public
  search records failed searches through `RegistrarBusquedaAsync`), that part becomes an Application port
  (`IBusquedaFallidaService`) with an unchanged Infrastructure implementation, and only the controller use cases
  move to handlers.
- **Process-local cache:** state the old service kept in `IMemoryCache` (the DatosUtiles emergency contacts) goes
  behind a small Application port (`IEmergencyContactsCache`) implemented in Infrastructure with the same key,
  expiration and priority. `ICacheService`/`ICacheableQuery` is not a drop-in replacement: it is distributed
  (Redis when configured), serializes values and has no invalidation.
- **Provider-specific queries:** when a query uses something EF InMemory cannot run (the public search uses
  `EF.Functions.ILike`), it moves verbatim into an Infrastructure read service behind an Application port
  (`ISearchReadService`) that returns small rows (`SearchHit`); the handler keeps scoring, snippets and
  orchestration and is tested with a fake port. The SQL itself is characterized over HTTP against a throwaway
  PostGIS database with `PostgresApiFactory` and `[PostgresFact]` (skipped unless `SAMAIPATA_TEST_POSTGRES` is set;
  the database name must start with `samaipata_test` because the Testing host recreates it).
- **Aggregated read models:** cross-entity reads that are projected in SQL (the offline bundle, the dashboard
  counters, rankings and heatmap) move verbatim into Infrastructure read services behind Application ports
  (`IOfflineBundleReader` returns entities and the handler maps them; `IDashboardReadService` returns the
  projected DTO and the handler forwards it). The dashboard keeps one context per query from
  `IDbContextFactory` so its parallel counters still work.
- **Controllers outside the slice:** when a controller that is not being migrated still uses the old service, the
  service can stay as a thin facade over `ISender` (with a `global using` alias for a moved DTO name) until that
  controller moves. AdminController was the last such case; it now uses `ISender` directly and the facade is gone.
- **Explicit request validator:** when a request DTO is validated by an API-side FluentValidation validator called
  explicitly (Carretera `PUT estado`, `UpdateEstadoCarreteraDtoValidator` answering `ValidationProblemDetails`), the
  controller keeps injecting that `IValidator<TDto>` next to `ISender` and validates before sending. Do not move it
  into an Application command validator: `ValidationBehavior` would answer the `GlobalExceptionHandler` shape.
- **Write side effects:** effects the old controller or service ran after a write (Carretera: removing the distributed
  status cache, the fire-and-forget push alert, publishing `CarreteraCacheInvalidatedNotification`) move into the
  command handler in the same order (`IPublisher` for notifications), so the controller only sends.
- **Host singletons:** in-memory state owned by an Infrastructure worker (`AbcSyncStatus`) is read through a small
  Application port (`IAbcSyncStatusReader`) with an Infrastructure adapter, instead of `[FromServices]` in the
  controller.
- **Exception outcomes kept as exceptions:** when the old controller turned *any* `InvalidOperationException` into an
  `ApiError` 400 (Servicios create/update: the destacados limit, but also EF tracking errors such as re-sending an
  existing image id), the handler keeps throwing and the controller keeps its `try/catch` around `ISender.Send`;
  a result record would change the answer for the EF case.
- **Shared read model:** when two endpoints serialize the same shape (the Servicios endpoints and the servicios of the
  offline bundle), they share one Application DTO (`ServicioReadDto`) and keep separate mapping functions where the
  fill rules differ (`ServicioMapping.ToReadDto` applies display fallbacks, `OfflineMapping.ToServicio` does not).
- **Library-backed helpers:** a library used by a use case but referenced only by the API project (HtmlSanitizer)
  goes behind an Application port (`IHtmlSanitizer`); the adapter stays in API composition until the package moves.
- **Known defects:** behavior that characterization exposed as wrong is kept and commented during the move, and fixed
  in a separate change that flips the pinned test first (for example the Ubicaciones slug overwrite on update and the
  500 when Categorias is created without `tipo`, both fixed in 7448e92).
