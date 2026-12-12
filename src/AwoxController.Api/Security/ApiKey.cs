using System.Security.Cryptography;
using System.Text;

namespace AwoxController.Api.Security;

/// <summary>
/// The static API key check shared by the REST controllers (<see cref="AuthorizeViaApiKeyAttribute"/>) and
/// the SignalR hub middleware in <c>Program.cs</c>.
/// <para>
/// If the configured key (<c>Auth:ApiKey</c>) is empty/whitespace the API is <b>open</b> — no check at all.
/// Otherwise the caller must present the key via any of:
/// </para>
/// <list type="bullet">
///   <item><c>X-Api-Key: &lt;key&gt;</c> header</item>
///   <item><c>Authorization: Bearer &lt;key&gt;</c> header</item>
///   <item><c>?apiKey=&lt;key&gt;</c> query string (handy for TV/widget embeds that can't set headers)</item>
///   <item><c>?access_token=&lt;key&gt;</c> — only where enabled (SignalR): browser SignalR clients can't set
///   headers on a WebSocket, so the JS client sends <c>accessTokenFactory</c>'s value this way.</item>
/// </list>
/// The comparison is constant-time.
/// </summary>
public static class ApiKey
{
    public const string HeaderName = "X-Api-Key";
    public const string QueryName = "apiKey";
    public const string SignalRQueryName = "access_token";
    public const string ConfigKey = "Auth:ApiKey";

    /// <summary>True when no key is configured (open API) or the request presents the configured key.</summary>
    public static bool IsAuthorized(HttpRequest request, string? configuredKey, bool allowSignalRAccessToken = false)
    {
        if (string.IsNullOrWhiteSpace(configuredKey))
            return true;

        return TryGetPresentedKey(request, allowSignalRAccessToken, out var presented)
            && FixedTimeEquals(presented, configuredKey);
    }

    private static bool TryGetPresentedKey(HttpRequest request, bool allowSignalRAccessToken, out string key)
    {
        if (request.Headers.TryGetValue(HeaderName, out var headerVal) && !string.IsNullOrEmpty(headerVal))
        {
            key = headerVal.ToString();
            return true;
        }

        var auth = request.Headers.Authorization.ToString();
        const string bearer = "Bearer ";
        if (auth.StartsWith(bearer, StringComparison.OrdinalIgnoreCase))
        {
            key = auth[bearer.Length..].Trim();
            return key.Length > 0;
        }

        if (request.Query.TryGetValue(QueryName, out var queryVal) && !string.IsNullOrEmpty(queryVal))
        {
            key = queryVal.ToString();
            return true;
        }

        if (allowSignalRAccessToken
            && request.Query.TryGetValue(SignalRQueryName, out var tokenVal) && !string.IsNullOrEmpty(tokenVal))
        {
            key = tokenVal.ToString();
            return true;
        }

        key = "";
        return false;
    }

    private static bool FixedTimeEquals(string a, string b)
        => CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
}
