using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PracticeApi.Auth;

namespace PracticeApi.Controllers;

// Attribute-style authorization for controllers. (The minimal API equivalents are in Program.cs under /auth.)
[ApiController]
[Route("secure")]
[Authorize]   // on the class: every action needs an authenticated user unless it says otherwise
public class SecureController(IAuthorizationService authorization) : ControllerBase
{
    private static readonly Document[] Documents =
    [
        new(1, "alice", "Alice's business plan"),
        new(2, "bob", "Bob's homework"),
    ];

    // [AllowAnonymous] overrides the class-level [Authorize].
    [HttpGet("public")]
    [AllowAnonymous]
    public IActionResult Public() => Ok("Anyone can see this, token or not.");

    // Inherits [Authorize] from the class: no token -> 401.
    [HttpGet("hello")]
    public IActionResult Hello() => Ok($"Hello {User.Identity?.Name}, you are authenticated.");

    // Role-based: authenticated but not in the role -> 403.
    [HttpGet("admin")]
    [Authorize(Roles = "Admin")]
    public IActionResult Admin() => Ok("Admins only.");

    // Stacked attributes are ANDed: the caller must be an Admin AND pass the PremiumOnly policy.
    [HttpGet("admin-premium")]
    [Authorize(Roles = "Admin")]
    [Authorize(Policy = "PremiumOnly")]
    public IActionResult AdminPremium() => Ok("Premium admins only.");

    // Resource-based: load the document first, then ask the authorization service about *this* document.
    [HttpGet("documents/{id:int}")]
    public async Task<IActionResult> GetDocument(int id)
    {
        var document = Documents.FirstOrDefault(d => d.Id == id);
        if (document is null) return NotFound();

        var result = await authorization.AuthorizeAsync(User, document, "DocumentOwner");
        return result.Succeeded ? Ok(document) : Forbid();
    }
}
