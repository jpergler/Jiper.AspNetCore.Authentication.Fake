# Jiper.AspNetCore.Authentication.Fake

A fake sign-in for ASP.NET Core. Instead of authenticating against an identity provider, you pick one of a few users from a page, and the application gets a signed-in user with their claims.

It is for local development, automated tests and AI agents browsing the application. **It is not for production.** Anybody can sign in as anybody, so the package refuses to run outside the environments you allow.

- The scheme and endpoints register the standard way: `AddAuthentication().AddFakeSignIn()` and `app.MapFakeSignIn()`.
- It runs only in `Development` by default. The application refuses to start anywhere else unless you list the environment.
- Users come from `appsettings`, from code, or from your own async source, such as a database.
- You can sign in from the page, or by a direct link meant for tests and agents.
- A hook shapes the claims the way your real sign-in issues them, for example Microsoft Entra ID.
- A `dotnet publish` in Release fails if the application references the package, unless you opt in.

## Getting started

```shell
dotnet add package Jiper.AspNetCore.Authentication.Fake
```

```csharp
using Jiper.AspNetCore.Authentication.Fake;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAuthentication(FakeAuthenticationDefaults.AuthenticationScheme)
    .AddFakeSignIn();
builder.Services.AddAuthorization();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();
app.MapFakeSignIn();

app.MapGet("/", (HttpContext context) => $"Hello, {context.User.Identity!.Name}")
    .RequireAuthorization();

app.Run();
```

Add the users to `appsettings.Development.json`:

```json
{
  "FakeAuthentication": {
    "Users": [
      { "Id": "3f0c6a52-0d7e-4c1b-9f43-2b8f1a7e5d10", "Name": "Alice Admin", "Email": "alice@example.test", "Roles": [ "Admin" ] },
      { "Id": "8b2e4d71-6a95-4f0e-b3c8-71d9e0a4c6f2", "Name": "Bob Reader", "Claims": { "department": "Sales" } }
    ]
  }
}
```

An anonymous visitor to a protected page is sent to `/_fake-sign-in`. They pick a user and come back signed in.

The sign-in endpoints allow anonymous access, so they stay reachable behind a fallback policy that requires a signed-in user.

### In development only

Most applications use a real sign-in in production and this one only locally. Register it conditionally:

```csharp
var authentication = builder.Services.AddAuthentication(
    builder.Environment.IsDevelopment() ? FakeAuthenticationDefaults.AuthenticationScheme : OpenIdConnectDefaults.AuthenticationScheme);

if (builder.Environment.IsDevelopment())
{
    authentication.AddFakeSignIn();
}
else
{
    authentication.AddMicrosoftIdentityWebApp(builder.Configuration);
}

// ...
if (app.Environment.IsDevelopment())
{
    app.MapFakeSignIn();
}
```

Better still, keep the package out of a released build entirely. Reference it only in Debug and put its call sites under `#if DEBUG`:

```xml
<PackageReference Include="Jiper.AspNetCore.Authentication.Fake" Condition="'$(Configuration)' == 'Debug'" />
```

## The users

**`Id`** must be stable. It is issued as `ClaimTypes.NameIdentifier`, and whatever the application stores about the user hangs off it.

**`Name`** is issued under `NameClaimType` (`ClaimTypes.Name` by default).

**`Email`** is optional and issued as `ClaimTypes.Email`.

**`Roles`** are issued under `RoleClaimType` (`ClaimTypes.Role` by default), so `User.IsInRole` and `RequireRole` work.

**`Claims`** holds any further claims, by claim type.

Every user needs an `Id` and a `Name`, and no two users may share an `Id`. A list that breaks these rules is refused.

The source is asked every time the page is shown and every time somebody signs in. A change to the users applies without a restart, and that includes an edited `appsettings` file.

### From code

```csharp
builder.Services.AddFakeUsers(
    new FakeUser { Id = "alice", Name = "Alice Admin", Roles = ["Admin"] },
    new FakeUser { Id = "bob", Name = "Bob Reader" });
```

### From your own source

Implement `IFakeUserSource`. It is registered as scoped, so it can depend on a database context or another scoped service:

```csharp
builder.Services.AddFakeUserSource<UsersFromDatabase>();

sealed class UsersFromDatabase(AppDbContext db) : IFakeUserSource
{
    public async ValueTask<IReadOnlyList<FakeUser>> GetUsersAsync(CancellationToken cancellationToken) =>
        await db.Users
            .Select(user => new FakeUser { Id = user.Id.ToString(), Name = user.DisplayName, Email = user.Email })
            .ToListAsync(cancellationToken);
}
```

For a short source, a delegate does without a class:

```csharp
builder.Services.AddFakeUserSource((services, cancellationToken) => /* ... */);
```

## Shaping the claims

The rest of the application should not care which sign-in is plugged in. `OnSigningIn` lets you issue claims the way the real one would.

It gets the fake user, the identity about to be issued and the request, so the request's services are available too:

```csharp
.AddFakeSignIn(options =>
{
    // the claims Microsoft.Identity.Web issues for Microsoft Entra ID
    options.OnSigningIn = context =>
    {
        context.Identity.AddClaim(new Claim("http://schemas.microsoft.com/identity/claims/objectidentifier", context.User.Id));
        context.Identity.AddClaim(new Claim("http://schemas.microsoft.com/identity/claims/tenantid", "00000000-0000-0000-0000-000000000001"));
        context.Identity.AddClaim(new Claim("preferred_username", context.User.Email ?? context.User.Id));
        return Task.CompletedTask;
    };
});
```

## Endpoints

| Endpoint | What it does |
|---|---|
| `GET /_fake-sign-in` | The page with the users to pick from, and the sign-out button for whoever is signed in |
| `POST /_fake-sign-in/sign-in` | Signs in the picked user (the page's form, with an antiforgery token) |
| `POST /_fake-sign-in/sign-out` | Signs out (the page's form, with an antiforgery token) |
| `GET /_fake-sign-in/as/{userId}` | Signs in directly, without the page |
| `GET /_fake-sign-in/sign-out` | Signs out directly |
| `GET /_fake-sign-in/access-denied` | Where a signed-in user without access to a page is sent |

The two direct links exist for tests and agents.

Every endpoint takes an optional `ReturnUrl`. It is followed only when it leads back into the same site. An address on another site is replaced by the application's root.

### In tests and for agents

A test signs in by opening `/_fake-sign-in/as/alice?ReturnUrl=/orders` and then carries on with the cookie it got. With Playwright:

```js
await page.goto('https://localhost:5001/_fake-sign-in/as/alice?ReturnUrl=/orders');
```

## Options

```csharp
.AddFakeSignIn(options =>
{
    options.AllowedEnvironments.Add("Testing");   // Development only by default
    options.Path = "/dev/sign-in";                // /_fake-sign-in by default
    options.AllowDirectSignIn = false;            // only the page's forms, no direct links
    options.NameClaimType = "name";               // ClaimTypes.Name by default
    options.RoleClaimType = "roles";              // ClaimTypes.Role by default
    options.Texts.Title = "Testovací přihlášení"; // every text of the page can be translated
});
```

The scheme is a cookie scheme named `Fake`, and its cookie is `.Jiper.FakeSignIn`. To change the cookie further, configure `CookieAuthenticationOptions` for that scheme name.

## Safety

The package guards against reaching production in two ways:

- **At startup.** In an environment that is not in `AllowedEnvironments`, the host fails to start with an `OptionsValidationException`. It does not quietly let people in.
- **At publish.** `dotnet publish -c Release` of an application that references the package fails with `JIPERFAKE001`. If a Release build really is meant for an environment that runs the fake sign-in, opt in:

  ```xml
  <AllowFakeAuthenticationInRelease>true</AllowFakeAuthenticationInRelease>
  ```

## License

MIT
