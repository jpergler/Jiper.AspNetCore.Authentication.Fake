using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;

namespace Jiper.AspNetCore.Authentication.Fake.Tests;

/// <summary>A client of the test server that keeps cookies between requests and does not follow redirects.</summary>
internal sealed partial class Browser : IDisposable
{
    private readonly HttpClient client;

    public Browser(WebApplication app)
    {
        var server = app.GetTestServer();
        client = new HttpClient(new CookieHandler(new CookieContainer()) { InnerHandler = server.CreateHandler() })
        {
            BaseAddress = server.BaseAddress,
        };
    }

    public Task<HttpResponseMessage> GetAsync(string url) => client.GetAsync(url, TestContext.Current.CancellationToken);

    public async Task<string> GetStringAsync(string url)
    {
        var response = await GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
    }

    public Task<HttpResponseMessage> PostAsync(string url, IDictionary<string, string> form) =>
        client.PostAsync(url, new FormUrlEncodedContent(form), TestContext.Current.CancellationToken);

    /// <summary>Opens the page and submits its form the way the browser would, with the antiforgery token it carries.</summary>
    public async Task<HttpResponseMessage> SignInThroughPageAsync(string userId, string page = "/_fake-sign-in")
    {
        var html = await GetStringAsync(page);
        var form = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = AntiforgeryToken(html),
            ["userId"] = userId,
        };
        if (HiddenReturnUrl().Match(html) is { Success: true } returnUrl)
        {
            form["ReturnUrl"] = WebUtility.HtmlDecode(returnUrl.Groups[1].Value);
        }

        return await PostAsync("/_fake-sign-in/sign-in", form);
    }

    public static string AntiforgeryToken(string html) => WebUtility.HtmlDecode(Token().Match(html).Groups[1].Value);

    public void Dispose() => client.Dispose();

    [GeneratedRegex("name=\"__RequestVerificationToken\" value=\"([^\"]+)\"")]
    private static partial Regex Token();

    [GeneratedRegex("name=\"ReturnUrl\" value=\"([^\"]*)\"")]
    private static partial Regex HiddenReturnUrl();

    private sealed class CookieHandler(CookieContainer cookies) : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var uri = request.RequestUri!;
            if (cookies.GetCookieHeader(uri) is { Length: > 0 } header)
            {
                request.Headers.Add("Cookie", header);
            }

            var response = await base.SendAsync(request, cancellationToken);
            if (response.Headers.TryGetValues("Set-Cookie", out var setCookies))
            {
                foreach (var setCookie in setCookies)
                {
                    cookies.SetCookies(uri, setCookie);
                }
            }

            return response;
        }
    }
}
