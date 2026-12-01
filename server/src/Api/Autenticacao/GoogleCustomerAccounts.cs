using System.Data;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using Xaquiamuni.Infraestrutura.Identidade;
using Xaquiamuni.Infraestrutura.Persistencia;

namespace Xaquiamuni.Api.Autenticacao;

internal sealed class GoogleCustomerAccounts(
    UserManager<XaquiamuniUser> users, XaquiamuniSignInManager signIn,
    XaquiamuniDbContext database, IOptionsMonitor<CookieAuthenticationOptions> cookies, TimeProvider clock)
{
    internal const string Provider = "Google";
    internal const string Purpose = "google-purpose";
    internal const string Link = "link";
    internal const string Login = "login";
    private const string Pending = "PendingExplicitLink";

    internal async Task<IResult?> AuthorizeLink(HttpContext context, string password, AuthenticationProperties properties)
    {
        var session = await ReadSession(context);
        if (session is null)
            return Results.Unauthorized();

        await using var transaction = await BeginLinkTransaction(context.RequestAborted);
        database.ChangeTracker.Clear();
        var user = await users.FindByIdAsync(session.Value.UserId);
        if (!await IsEligible(user))
            return Results.StatusCode(StatusCodes.Status403Forbidden);

        var result = await signIn.CheckPasswordSignInAsync(user!, password, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            await transaction.CommitAsync(context.RequestAborted);
            return Results.Unauthorized();
        }

        var nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        properties.Items[Purpose] = Link;
        properties.Items["google-user"] = session.Value.UserId;
        properties.Items["google-session"] = session.Value.Fingerprint;
        properties.Items["google-stamp"] = await users.GetSecurityStampAsync(user!);
        properties.Items["google-attempt"] = nonce;
        properties.Items["google-expiry"] = (clock.GetUtcNow() + GoogleAuthentication.AttemptLifetime)
            .ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture);
        EnsureSucceeded(await users.SetAuthenticationTokenAsync(user!, Provider, Pending, nonce));
        await transaction.CommitAsync(context.RequestAborted);
        return null;
    }

    internal async Task<IResult> CompleteLink(HttpContext context, ClaimsPrincipal google, AuthenticationProperties proof)
    {
        var session = await ReadSession(context);
        if (session is null || !Matches(proof, "google-user", session.Value.UserId)
            || !Matches(proof, "google-session", session.Value.Fingerprint)
            || !proof.Items.TryGetValue("google-expiry", out var expiration)
            || !long.TryParse(expiration, out var expiry)
            || expiry <= clock.GetUtcNow().ToUnixTimeSeconds())
            return Results.Unauthorized();

        await using var transaction = await BeginLinkTransaction(context.RequestAborted);
        database.ChangeTracker.Clear();
        var user = await users.FindByIdAsync(session.Value.UserId);
        if (!await IsEligible(user) || expiry <= clock.GetUtcNow().ToUnixTimeSeconds()
            || !Matches(proof, "google-stamp", await users.GetSecurityStampAsync(user!)))
            return Results.Unauthorized();

        var pending = await users.GetAuthenticationTokenAsync(user!, Provider, Pending);
        if (pending is null || !Matches(proof, "google-attempt", pending))
            return Results.Unauthorized();

        EnsureSucceeded(await users.RemoveAuthenticationTokenAsync(user!, Provider, Pending));
        var subject = google.FindFirstValue("sub")!;
        var current = (await users.GetLoginsAsync(user!))
            .Where(login => string.Equals(login.LoginProvider, Provider, StringComparison.OrdinalIgnoreCase)).ToArray();
        IResult result;
        if (string.IsNullOrWhiteSpace(google.FindFirstValue("email"))
            || !bool.TryParse(google.FindFirstValue("email_verified"), out var verified) || !verified)
            result = Results.BadRequest(new { code = "google_email_not_verified" });
        else if (current.Length == 1 && current[0].ProviderKey == subject)
            result = Results.NoContent();
        else if (current.Length != 0 || await users.FindByLoginAsync(Provider, subject) is not null)
            result = Results.Conflict(new { code = "google_link_unavailable" });
        else
        {
            EnsureSucceeded(await users.AddLoginAsync(user!, new UserLoginInfo(Provider, subject, Provider)));
            result = Results.NoContent();
        }
        await transaction.CommitAsync(context.RequestAborted);
        return result;
    }

    internal async Task<IResult> SignInLinked(HttpContext context, ClaimsPrincipal google, string destination)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, context.RequestAborted);
        database.ChangeTracker.Clear();
        var subject = google.FindFirstValue("sub")!;
        var user = await users.FindByLoginAsync(Provider, subject);
        if (!await IsEligible(user)
            // The SQL collation may be case-insensitive, whereas an OIDC subject is case-sensitive.
            || !(await users.GetLoginsAsync(user!)).Any(login => login.LoginProvider == Provider && login.ProviderKey == subject))
            return LinkedLoginUnavailable();

        var result = await signIn.ExternalLoginSignInAsync(Provider, subject, isPersistent: false, bypassTwoFactor: false);
        // The transaction is read-only. Dispose it before the response is sent.
        return result.Succeeded ? Results.LocalRedirect(destination) : LinkedLoginUnavailable();
    }

    private static IResult LinkedLoginUnavailable() =>
        Results.Json(new { code = "google_login_unavailable", message = "Use o método de acesso da sua conta." },
            statusCode: StatusCodes.Status401Unauthorized);

    private async Task<bool> IsEligible(XaquiamuniUser? user)
    {
        if (user is null || !await users.IsEmailConfirmedAsync(user) || await users.IsLockedOutAsync(user))
            return false;

        var roles = await users.GetRolesAsync(user);
        return roles.Count == 1 && roles[0] == XaquiamuniRoles.Cliente && await signIn.CanSignInAsync(user);
    }

    private async Task<(string UserId, string Fingerprint)?> ReadSession(HttpContext context)
    {
        var authentication = await context.AuthenticateAsync(AuthenticationConfiguration.CookieScheme);
        var userId = users.GetUserId(authentication.Principal ?? new ClaimsPrincipal());
        var options = cookies.Get(AuthenticationConfiguration.CookieScheme);
        var cookie = options.CookieManager.GetRequestCookie(context, AuthenticationConfiguration.CookieName);
        if (!authentication.Succeeded || userId is null || string.IsNullOrEmpty(cookie))
            return null;

        return (userId, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(cookie))));
    }

    private static bool Matches(AuthenticationProperties proof, string key, string value) =>
        proof.Items.TryGetValue(key, out var actual) && actual == value;

    private async Task<IDbContextTransaction> BeginLinkTransaction(CancellationToken ct)
    {
        var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            await database.Database.ExecuteSqlRawAsync("""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource = N'GoogleExplicitLink', @LockMode = 'Exclusive',
                    @LockOwner = 'Transaction', @LockTimeout = 5000, @DbPrincipal = 'public';
                IF @result < 0 THROW 51000, 'Google link lock unavailable', 1;
                """, ct);
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException("A operação de vínculo Google não pôde ser persistida.");
    }
}
