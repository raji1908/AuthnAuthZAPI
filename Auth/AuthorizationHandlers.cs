using System.Globalization;
using Microsoft.AspNetCore.Authorization;

namespace PracticeApi.Auth;

// ---------- Custom requirement + handler ----------
// A requirement is the data ("must be 18"); a handler is the logic that checks it.
// A handler calls context.Succeed(...) to pass. Doing nothing means "not satisfied" (-> 403).
public class MinimumAgeRequirement(int minimumAge) : IAuthorizationRequirement
{
    public int MinimumAge { get; } = minimumAge;
}

public class MinimumAgeHandler : AuthorizationHandler<MinimumAgeRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, MinimumAgeRequirement requirement)
    {
        var claim = context.User.FindFirst("birthdate");
        if (claim is null ||
            !DateOnly.TryParseExact(claim.Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var birthDate))
            return Task.CompletedTask;

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var age = today.Year - birthDate.Year;
        if (birthDate > today.AddYears(-age)) age--;

        if (age >= requirement.MinimumAge)
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

// ---------- Resource-based authorization ----------
// Some decisions need the actual object ("is this *your* document?"), which isn't known
// until the action loads it. So the action calls IAuthorizationService.AuthorizeAsync(user, resource, policy).
public record Document(int Id, string Owner, string Title);

public class DocumentOwnerRequirement : IAuthorizationRequirement { }

public class DocumentOwnerHandler : AuthorizationHandler<DocumentOwnerRequirement, Document>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context, DocumentOwnerRequirement requirement, Document resource)
    {
        if (context.User.IsInRole("Admin") || context.User.FindFirst("sub")?.Value == resource.Owner)
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
