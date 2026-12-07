namespace PracticeApi.Auth;

public record LoginRequest(string Username, string Password);

public record AppUser(int id, string Username, string Password, string[] Roles, string Subscription, DateOnly BirthDate);

public interface IUserStore
{
    AppUser? Validate(string username, string password);
}

// A fake user database so the samples have something to log in with.
// Real apps never store plain-text passwords: use ASP.NET Core Identity (PasswordHasher)
// or an external identity provider (Entra ID, Auth0, Keycloak...) that issues the tokens for you.
public class InMemoryUserStore : IUserStore
{
    private static readonly AppUser[] Users =
    [
        // alice: Admin, premium subscriber, adult
        new(1, "alice", "alice123", ["Admin", "User"], "premium", new DateOnly(1990, 5, 1)),
        // bob: plain User, free plan, under 18
        new(2, "bob", "bob123", ["User"], "free", new DateOnly(2012, 3, 15)),
    ];

    public AppUser? Validate(string username, string password) =>
        Users.FirstOrDefault(u =>
            u.Username.Equals(username, StringComparison.OrdinalIgnoreCase) && u.Password == password);
}
