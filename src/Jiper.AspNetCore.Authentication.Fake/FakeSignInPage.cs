using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Antiforgery;

namespace Jiper.AspNetCore.Authentication.Fake;

/// <summary>
/// The page with the users to pick from: one self-contained HTML document, everything encoded, so
/// it fits any application without a view engine or static files of its own.
/// </summary>
internal sealed class FakeSignInPage(
    FakeSignInTexts texts,
    IReadOnlyList<FakeUser> users,
    string basePath,
    AntiforgeryTokenSet antiforgery,
    string? returnUrl,
    string? signedInAs,
    string? message)
{
    private const string Style = """
        body{font-family:system-ui,sans-serif;background:#f4f5f7;color:#1f2328;margin:0;padding:3rem 1rem}
        main{max-width:28rem;margin:0 auto;background:#fff;border-radius:.75rem;padding:2rem;box-shadow:0 1px 3px rgba(0,0,0,.12)}
        h1{font-size:1.25rem;margin:0 0 .5rem}p{margin:0 0 1rem}
        .warning{background:#fff4e5;color:#7a4b00;border-radius:.5rem;padding:.75rem;font-size:.875rem}
        .message{background:#eaf2ff;color:#0b3d91;border-radius:.5rem;padding:.75rem;font-size:.875rem}
        .users{display:flex;flex-direction:column;gap:.5rem}
        .users button{display:flex;flex-direction:column;align-items:flex-start;gap:.125rem;width:100%;text-align:left;
          font:inherit;background:#fff;border:1px solid #d0d7de;border-radius:.5rem;padding:.75rem 1rem;cursor:pointer}
        .users button:hover{border-color:#0969da;background:#f6f8fa}
        .detail{font-size:.8125rem;color:#59636e}
        .signed-in{display:flex;justify-content:space-between;align-items:center;gap:1rem;margin-bottom:1rem;font-size:.875rem}
        .signed-in button{font:inherit;background:none;border:1px solid #d0d7de;border-radius:.375rem;padding:.25rem .75rem;cursor:pointer}
        """;

    private readonly HtmlEncoder encoder = HtmlEncoder.Default;

    public string Render()
    {
        var html = new StringBuilder();
        html.Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\">")
            .Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">")
            .Append("<meta name=\"robots\" content=\"noindex\">")
            .Append("<title>").Append(Encode(texts.Title)).Append("</title>")
            .Append("<style>").Append(Style).Append("</style></head><body><main>")
            .Append("<h1>").Append(Encode(texts.Title)).Append("</h1>");

        if (message is not null)
        {
            html.Append("<p class=\"message\" role=\"status\">").Append(Encode(message)).Append("</p>");
        }

        if (signedInAs is not null)
        {
            html.Append("<form class=\"signed-in\" method=\"post\" action=\"").Append(Encode(FakeSignInEndpoints.SignOutAction(basePath))).Append("\">")
                .Append("<span>").Append(Encode(texts.SignedInAs)).Append(" <strong>").Append(Encode(signedInAs)).Append("</strong></span>");
            AppendAntiforgery(html);
            html.Append("<button type=\"submit\">").Append(Encode(texts.SignOut)).Append("</button></form>");
        }

        html.Append("<p>").Append(Encode(texts.Prompt)).Append("</p>")
            .Append("<p class=\"warning\">").Append(Encode(texts.Warning)).Append("</p>");

        if (users.Count == 0)
        {
            html.Append("<p>").Append(Encode(texts.NoUsers)).Append("</p>");
        }
        else
        {
            html.Append("<form class=\"users\" method=\"post\" action=\"").Append(Encode(FakeSignInEndpoints.SignInAction(basePath))).Append("\">");
            AppendAntiforgery(html);
            if (returnUrl is not null)
            {
                AppendHidden(html, FakeSignInEndpoints.ReturnUrlParameter, returnUrl);
            }

            foreach (var user in users)
            {
                html.Append("<button type=\"submit\" name=\"").Append(FakeSignInEndpoints.UserIdField)
                    .Append("\" value=\"").Append(Encode(user.Id)).Append("\">")
                    .Append("<strong>").Append(Encode(user.Name)).Append("</strong>");
                if (Detail(user) is { Length: > 0 } detail)
                {
                    html.Append("<span class=\"detail\">").Append(Encode(detail)).Append("</span>");
                }

                html.Append("</button>");
            }

            html.Append("</form>");
        }

        return html.Append("</main></body></html>").ToString();
    }

    private static string Detail(FakeUser user) =>
        string.Join(" · ", new[] { user.Email, user.Roles.Count > 0 ? string.Join(", ", user.Roles) : null }.Where(part => !string.IsNullOrWhiteSpace(part)));

    private void AppendAntiforgery(StringBuilder html)
    {
        if (antiforgery.FormFieldName is { } name && antiforgery.RequestToken is { } token)
        {
            AppendHidden(html, name, token);
        }
    }

    private void AppendHidden(StringBuilder html, string name, string value) =>
        html.Append("<input type=\"hidden\" name=\"").Append(Encode(name)).Append("\" value=\"").Append(Encode(value)).Append("\">");

    private string Encode(string value) => encoder.Encode(value);
}
