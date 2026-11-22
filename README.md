# .NET Practice Project

A small ASP.NET Core minimal API for practising dependency injection and middleware.
Written without compiling (no .NET SDK in the authoring environment), so fix any typo the first build reports.

## 1. Install the .NET SDK (macOS)

```bash
brew install --cask dotnet-sdk     # or download from https://dotnet.microsoft.com/download
dotnet --version
```

If the version is below 10, open `PracticeApi/PracticeApi.csproj` and change `<TargetFramework>net10.0</TargetFramework>` to match (for example `net9.0` or `net8.0`).

## 2. Run it

```bash
cd PracticeApi
dotnet run
```

The API listens on http://localhost:5080. Use `PracticeApi/requests.http` (VS Code REST Client, Rider, or Visual Studio), or curl:

```bash
curl http://localhost:5080/lifetimes
curl -X POST http://localhost:5080/orders -H "Content-Type: application/json" \
  -d '{"id":1,"customerEmail":"sam@example.com","total":49.99}'
curl -i http://localhost:5080/admin/ping
curl -i -H "X-Api-Key: dev-key" http://localhost:5080/admin/ping
curl -i http://localhost:5080/boom
```

## 3. What to look at

| File | Concept |
|---|---|
| `Program.cs` | Service registration (singleton, scoped, transient), pipeline order, `UseWhen` branch, short-circuiting, endpoints |
| `Services/Operations.cs` + `/lifetimes` | Same class, three lifetimes; call it repeatedly and compare the GUIDs |
| `Services/EmailSender.cs` | Options pattern (`IOptions<T>`), a singleton service |
| `Services/OrderService.cs` | Constructor injection, scoped service depending on a transient and a singleton |
| `Middleware/RequestTimingMiddleware.cs` | Custom middleware class and the `next` delegate |
| `Program.cs` (auth sections) | `AddAuthentication`/`AddJwtBearer`, policies, `UseAuthentication` → `UseAuthorization` order, `/auth/*` minimal API endpoints |
| `Auth/TokenService.cs` | Issuing a signed JWT with claims |
| `Auth/ApiKeyAuthenticationHandler.cs` | A custom authentication scheme (`AuthenticationHandler<T>`) |
| `Auth/AuthorizationHandlers.cs` | Custom requirement + handler (minimum age), resource-based authorization (document owner) |
| `Controllers/SecureController.cs` | `[Authorize]`, `[AllowAnonymous]`, roles, stacked policies, `IAuthorizationService` |

## 3a. Authentication and authorization in a nutshell

- **Authentication** answers "who is calling?". `UseAuthentication()` runs the default scheme (JWT bearer here), which reads the `Authorization: Bearer <token>` header, validates signature, issuer, audience and expiry, and sets `HttpContext.User`. A missing or bad token does not stop the request; the user is just anonymous.
- **Authorization** answers "may they do this?". `UseAuthorization()` reads the endpoint's `[Authorize]` / `RequireAuthorization(...)` metadata and evaluates the policy. Anonymous caller → **401** (challenge). Authenticated but failing the policy → **403** (forbid).
- **Order matters**: authentication, then authorization, both before the endpoints.
- **Policies** are named lists of requirements: `RequireRole`, `RequireClaim`, or your own `IAuthorizationRequirement` + `AuthorizationHandler<T>`.

Users for the samples: `alice / alice123` (Admin, premium, born 1990) and `bob / bob123` (User, free, born 2012). Run the requests at the bottom of `requests.http` top to bottom; the login requests store the tokens for the rest.

The JWT signing key and API key in `appsettings.json` are for local practice only. In a real app keep them out of source control (`dotnet user-secrets`, environment variables, or a vault), and usually let an identity provider issue the tokens.

## 4. Exercises

1. In `Program.cs`, move `app.UseExceptionHandler(...)` below `app.UseRequestTiming()` and hit `/boom`. What changes in the logs?
2. Make `ConsoleEmailSender` depend on `IOrderService` (scoped) while it stays a singleton. Run in Development: the container throws a scope-validation error (the captive dependency).
3. Add a `DbContext`-like scoped service and inject it into a middleware's `InvokeAsync`, not its constructor.
4. Register two `INotifier` implementations with keyed services (`AddKeyedSingleton`) and inject one by key.
5. Swap `app.UseAuthentication()` and `app.UseAuthorization()` and call `/auth/me` with a valid token. Why do you now get 401?
6. Add a fallback policy (`.SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())`) so every endpoint requires login by default, then add `.AllowAnonymous()` back where it's needed.
7. Put `[Authorize]` on `OrdersController` and make `/auth/service` accept *either* a JWT or an API key (`AddAuthenticationSchemes("Bearer", "ApiKey")`).
8. Set `ExpiryMinutes` to 1, log in, wait two minutes, and call `/auth/me`. Look at the `WWW-Authenticate` response header.
9. Add a test project: `dotnet new xunit -o PracticeApi.Tests`, reference `PracticeApi`, and test `OrderService` with a fake `IEmailSender`.

## 5. Handy commands

```bash
dotnet build              # compile
dotnet watch run          # restart on file changes
dotnet new sln && dotnet sln add PracticeApi    # create a solution file
dotnet new gitignore      # replace .gitignore with the full .NET one
```
