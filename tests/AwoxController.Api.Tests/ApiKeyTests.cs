using AwoxController.Api.Security;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace AwoxController.Api.Tests;

public class ApiKeyTests
{
    private const string Key = "correct-horse-battery-staple-0123";

    private static HttpRequest Request(Action<HttpRequest>? setup = null)
    {
        var request = new DefaultHttpContext().Request;
        setup?.Invoke(request);
        return request;
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void No_configured_key_means_open(string? configured)
        => Assert.True(ApiKey.IsAuthorized(Request(), configured));

    [Fact]
    public void Missing_key_is_rejected()
        => Assert.False(ApiKey.IsAuthorized(Request(), Key));

    [Fact]
    public void Header_with_correct_key_is_accepted()
        => Assert.True(ApiKey.IsAuthorized(Request(r => r.Headers[ApiKey.HeaderName] = Key), Key));

    [Fact]
    public void Header_with_wrong_key_is_rejected()
        => Assert.False(ApiKey.IsAuthorized(Request(r => r.Headers[ApiKey.HeaderName] = Key + "x"), Key));

    [Fact]
    public void Bearer_with_correct_key_is_accepted()
        => Assert.True(ApiKey.IsAuthorized(Request(r => r.Headers.Authorization = "Bearer " + Key), Key));

    [Fact]
    public void Empty_bearer_is_rejected()
        => Assert.False(ApiKey.IsAuthorized(Request(r => r.Headers.Authorization = "Bearer   "), Key));

    [Fact]
    public void ApiKey_query_is_accepted()
        => Assert.True(ApiKey.IsAuthorized(Request(r => r.QueryString = new QueryString("?apiKey=" + Key)), Key));

    [Fact]
    public void Access_token_query_is_ignored_by_default()
        => Assert.False(ApiKey.IsAuthorized(Request(r => r.QueryString = new QueryString("?access_token=" + Key)), Key));

    [Fact]
    public void Access_token_query_is_accepted_for_signalr()
        => Assert.True(ApiKey.IsAuthorized(
            Request(r => r.QueryString = new QueryString("?access_token=" + Key)), Key, allowSignalRAccessToken: true));

    [Fact]
    public void Wrong_access_token_is_rejected_for_signalr()
        => Assert.False(ApiKey.IsAuthorized(
            Request(r => r.QueryString = new QueryString("?access_token=nope")), Key, allowSignalRAccessToken: true));
}
