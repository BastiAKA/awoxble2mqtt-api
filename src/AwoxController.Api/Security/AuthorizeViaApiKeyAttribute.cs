using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AwoxController.Api.Security;

/// <summary>
/// Gates a controller (or action) behind the static API key from configuration (<c>Auth:ApiKey</c>).
/// <para>
/// If the configured key is empty/whitespace the API is <b>open</b> — no check at all. This keeps the
/// default LAN-appliance behaviour: set a key in <c>appsettings.json</c> only when you want protection.
/// </para>
/// When a key is configured, the caller must present it via the <c>X-Api-Key</c> header,
/// <c>Authorization: Bearer &lt;key&gt;</c> or <c>?apiKey=</c> (see <see cref="ApiKey"/>).
/// A missing/wrong key yields 401. The comparison is constant-time.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class AuthorizeViaApiKeyAttribute : Attribute, IAsyncAuthorizationFilter
{
    public const string HeaderName = ApiKey.HeaderName;
    public const string QueryName = ApiKey.QueryName;

    public Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var config = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        if (ApiKey.IsAuthorized(context.HttpContext.Request, config[ApiKey.ConfigKey]))
            return Task.CompletedTask;

        context.Result = new UnauthorizedObjectResult(new
        {
            error = "Missing or invalid API key.",
            hint = $"Send the key via the '{HeaderName}' header, 'Authorization: Bearer <key>', or '?{QueryName}='.",
        });
        return Task.CompletedTask;
    }
}
