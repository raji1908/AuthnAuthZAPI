using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace PracticeApi.Auth;

public class ApiKeyAuthenticationOptions : AuthenticationSchemeOptions
{
    public string HeaderName { get; set; } = "X-Api-Key";

    // API key -> client name. Bound from the "ApiKeyAuth" section of appsettings.json.
    public Dictionary<string, string> Keys { get; set; } = new();
}

// A custom authentication scheme. Compare it with the hand-written /admin middleware in Program.cs:
// that middleware decides "allowed or not" itself, while a handler only answers "who is this caller?"
// and leaves "are they allowed?" to the authorization middleware and policies.
//
// A handler has three possible answers:
//   NoResult()  - "no credentials of my kind here" (another scheme may still succeed)
//   Fail(...)   - "credentials present but invalid"
//   Success(..) - "here is the authenticated ClaimsPrincipal"
public class ApiKeyAuthenticationHandler(
    IOptionsMonitor<ApiKeyAuthenticationOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<ApiKeyAuthenticationOptions>(options, logger, encoder)
{
    public const string SchemeName = "ApiKey";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(Options.HeaderName, out var providedKey) || string.IsNullOrEmpty(providedKey))
            return Task.FromResult(AuthenticateResult.NoResult());

        // Note: a dictionary lookup is not a constant-time comparison. Fine for practice;
        // for real keys store hashes and compare with CryptographicOperations.FixedTimeEquals.
        if (!Options.Keys.TryGetValue(providedKey.ToString(), out var clientName))
            return Task.FromResult(AuthenticateResult.Fail("Invalid API key"));

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, clientName), new Claim("client_type", "service")],
            authenticationType: Scheme.Name);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
