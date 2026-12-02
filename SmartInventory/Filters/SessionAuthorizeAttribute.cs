using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc;
using SmartInventory.Common;

namespace SmartInventory.Filters;

/// <summary>
/// Registered GLOBALLY in Program.cs. Every action requires an authenticated
/// session unless it is marked with [SkipSessionAuthorize]. Optional role
/// names restrict the action to those roles, e.g. [SessionAuthorize("Admin")].
/// </summary>
public class SessionAuthorizeAttribute : ActionFilterAttribute
{
    private readonly string[] _roles;

    public SessionAuthorizeAttribute(params string[] roles) => _roles = roles;

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var metadata = context.ActionDescriptor.EndpointMetadata;

        // Allow the login screen (and any action explicitly marked as public).
        if (metadata.OfType<SkipSessionAuthorizeAttribute>().Any()) return;

        var http = context.HttpContext;
        var userId = http.Session.GetInt32(SD.SessionUserId);

        if (userId is null)
        {
            // Remember where the user wanted to go, then send them to login.
            var wanted = http.Request.Path + http.Request.QueryString;
            context.Result = new RedirectToActionResult("Login", "Account",
                new { returnUrl = wanted });
            return;
        }

        if (_roles.Length > 0)
        {
            var role = http.Session.GetString(SD.SessionRole);
            if (role is null || !_roles.Contains(role))
            {
                context.Result = new RedirectToActionResult("AccessDenied", "Account", null);
            }
        }
    }
}

/// <summary>Marks an action as public (no session required), e.g. the login page.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class SkipSessionAuthorizeAttribute : Attribute { }
