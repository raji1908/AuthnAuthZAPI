using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using PracticeApi.Auth;
using PracticeApi.Middleware;
using PracticeApi.Models;
using PracticeApi.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------- 1. Register services (the DI container) ----------
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("Email"));

builder.Services.AddSingleton<IEmailSender, ConsoleEmailSender>();   // one for the whole app
builder.Services.AddScoped<IOrderService, OrderService>();           // one per HTTP request
builder.Services.AddTransient<IOrderValidator, OrderValidator>();    // new each time requested
builder.Services.AddSingleton<IOrderRepository, OrderRepository>();                 
// Same class registered with three lifetimes, to see the difference at /lifetimes
builder.Services.AddTransient<IOperationTransient, Operation>();
builder.Services.AddScoped<IOperationScoped, Operation>();
builder.Services.AddSingleton<IOperationSingleton, Operation>();

// CORS: lets the Angular dev server (a different origin) call this API from the browser
builder.Services.AddCors(options => options.AddPolicy("Angular", policy => policy
    .WithOrigins("http://localhost:4200")
    .AllowAnyHeader()
    .AllowAnyMethod()));

builder.Services.AddControllers();   // discovers classes in Controllers/ (e.g. OrdersController)

// ---------- Authentication: "WHO is calling?" ----------
// A scheme is a named way of reading credentials. The default scheme (JWT bearer here) runs on
// every request in UseAuthentication(); other schemes run only when a policy or endpoint asks for them.
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
builder.Services.AddSingleton<IUserStore, InMemoryUserStore>();
builder.Services.AddSingleton<TokenService>();

var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>()
          ?? throw new InvalidOperationException("Missing Jwt section in appsettings.json");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)   // "Bearer" is the default scheme
    .AddJwtBearer(options =>
    {
        // Keep claim names as they appear in the token ("sub", "role") instead of long .NET URIs.
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = jwt.GetSecurityKey(),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),   // default is 5 minutes
            NameClaimType = "name",                  // -> User.Identity.Name
            RoleClaimType = "role",                  // -> User.IsInRole(...) and [Authorize(Roles = ...)]
        };
    })
    .AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(
        ApiKeyAuthenticationHandler.SchemeName,
        options => builder.Configuration.GetSection("ApiKeyAuth").Bind(options));

// ---------- Authorization: "is the caller ALLOWED?" ----------
// A policy is a named list of requirements. All of them must pass.
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"))
    .AddPolicy("PremiumOnly", policy => policy.RequireClaim("subscription", "premium"))
    .AddPolicy("AtLeast18", policy => policy.AddRequirements(new MinimumAgeRequirement(18)))
    .AddPolicy("DocumentOwner", policy => policy.AddRequirements(new DocumentOwnerRequirement()))
    .AddPolicy("ServiceClient", policy => policy
        .AddAuthenticationSchemes(ApiKeyAuthenticationHandler.SchemeName)   // use the API key scheme, not JWT
        .RequireAuthenticatedUser());

// Handlers for custom requirements are found through DI.
builder.Services.AddSingleton<IAuthorizationHandler, MinimumAgeHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, DocumentOwnerHandler>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();   // catches unhandled exceptions and returns a JSON error response
builder.Services.AddProblemDetails();   // returns ProblemDetails for 400/404/500 errors

var app = builder.Build();

// ---------- 2. Build the request pipeline (ORDER MATTERS) ----------
// Exception handling goes first so it can catch errors from everything below it.
app.UseExceptionHandler();

app.UseRequestTiming();   // custom middleware (see Middleware/RequestTimingMiddleware.cs)

// Branch-only middleware: requests under /admin need an API key, otherwise short-circuit.
app.UseWhen(ctx => ctx.Request.Path.StartsWithSegments("/admin"), branch =>
{
    branch.Use(async (context, next) =>
    {
        if (context.Request.Headers["X-Api-Key"] != "dev-key")
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Missing or invalid X-Api-Key");
            return;                       // no next(): the pipeline stops here
        }
        await next(context);
    });
});

// Authentication must come before authorization: authorization needs HttpContext.User to be filled in.
// Both go after routing (implicit in minimal hosting) and before the endpoints,
// so authorization can read the endpoint's [Authorize] / RequireAuthorization metadata.
app.UseCors("Angular");    // before auth so preflight (OPTIONS) requests are answered without credentials
app.UseAuthentication();   // runs the default scheme and sets HttpContext.User (anonymous if no/invalid token)
app.UseAuthorization();    // checks the endpoint's policy: not authenticated -> 401, authenticated but denied -> 403

// ---------- 3. Endpoints (the end of the pipeline) ----------
app.MapGet("/", () => "PracticeApi is running. Try /lifetimes, POST /orders, /admin/ping, /boom, POST /auth/login, /secure/hello");

// POST /orders is handled by Controllers/OrdersController.cs
app.MapControllers();

// Service parameters are injected directly into minimal API handlers.
// Within one request: transient IDs differ, scoped IDs match, singleton IDs always match.
app.MapGet("/lifetimes", (
    IOperationTransient transient1, IOperationTransient transient2,
    IOperationScoped scoped1, IOperationScoped scoped2,
    IOperationSingleton singleton1, IOperationSingleton singleton2) => new
{
    transient = new[] { transient1.Id, transient2.Id },
    scoped = new[] { scoped1.Id, scoped2.Id },
    singleton = new[] { singleton1.Id, singleton2.Id },
});

app.MapGet("/admin/ping", () => "pong (you passed the API key middleware)");

app.MapGet("/boom", () => { throw new InvalidOperationException("Test exception"); });

// ---------- Auth samples (minimal API style; controller style is in Controllers/SecureController.cs) ----------
var auth = app.MapGroup("/auth");

// Log in with alice/alice123 (Admin, premium, adult) or bob/bob123 (User, free, under 18).
auth.MapPost("/api/authenticate", (LoginRequest request, IUserStore users, TokenService tokens) =>
{
    var user = users.Validate(request.Username, request.Password);
    if (user is null) return Results.Unauthorized();

    var (token, expiresAt) = tokens.CreateToken(user);
    return Results.Ok(new { token, expiresAt });
}).AllowAnonymous();

// Any valid token. Shows what the authentication middleware put into HttpContext.User.
auth.MapGet("/me", (ClaimsPrincipal user) => new
{
    name = user.Identity?.Name,
    scheme = user.Identity?.AuthenticationType,
    isAdmin = user.IsInRole("Admin"),
    claims = user.Claims.Select(c => new { c.Type, c.Value }),
}).RequireAuthorization();

auth.MapGet("/admin", () => "Admin policy passed").RequireAuthorization("AdminOnly");                       // role
auth.MapGet("/premium", () => "Premium content").RequireAuthorization("PremiumOnly");                     // claim value
auth.MapGet("/adults", () => "You are at least 18").RequireAuthorization("AtLeast18");                    // custom handler
auth.MapGet("/service", (ClaimsPrincipal user) => $"Hello service '{user.Identity?.Name}'")             // API key scheme
    .RequireAuthorization("ServiceClient");

app.Run();
