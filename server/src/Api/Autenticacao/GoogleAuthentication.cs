using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Xaquiamuni.Api.Autenticacao;

internal sealed class GoogleAuthentication
{
    internal const string Scheme = "GoogleOidc";
    internal static readonly string ExternalScheme = IdentityConstants.ExternalScheme;
    private const string Authority = "https://accounts.google.com";
    internal const string Start = "/api/auth/google/start";
    internal const string LinkStart = "/api/auth/google/link";
    internal const string Callback = "/api/auth/google/callback";
    internal const string Complete = "/api/auth/google/complete";
    private const string ReturnKey = "return";
    internal static readonly TimeSpan AttemptLifetime = TimeSpan.FromMinutes(5);
    private static readonly HashSet<string> ReturnPaths = new(StringComparer.Ordinal)
    {
        "/", "/produtos", "/carrinho", "/checkout", "/minha-conta"
    };

    private readonly Uri? origin;
    private readonly string? clientId;
    private readonly string? clientSecret;
    private readonly string? upstreamHost;
    private readonly bool linkingEnabled;
    private readonly bool linkedLoginEnabled;

    private GoogleAuthentication(Uri? origin = null, string? clientId = null, string? clientSecret = null,
        string? upstreamHost = null, bool linkingEnabled = false, bool linkedLoginEnabled = false)
    {
        this.origin = origin;
        this.clientId = clientId;
        this.clientSecret = clientSecret;
        this.upstreamHost = upstreamHost;
        this.linkingEnabled = linkingEnabled;
        this.linkedLoginEnabled = linkedLoginEnabled;
    }

    internal static GoogleAuthentication Read(IConfiguration configuration)
    {
        var section = configuration.GetSection("Authentication:Google");
        if (ReadFlag(section, "RegistrationEnabled"))
            throw new InvalidOperationException("O cadastro com Google ainda não está disponível.");

        var linking = ReadFlag(section, "LinkingEnabled");
        var linkedLogin = ReadFlag(section, "LinkedLoginEnabled");
        if (!ReadFlag(section, "Enabled"))
            return new();

        var clientId = section["ClientId"];
        var secret = section["ClientSecret"];
        if (!IsCredential(clientId) || !clientId!.EndsWith(".apps.googleusercontent.com", StringComparison.Ordinal)
            || !IsCredential(secret))
            throw new InvalidOperationException("Configure o ClientId e o ClientSecret da autenticação Google.");

        if (!Uri.TryCreate(section["PublicOrigin"], UriKind.Absolute, out var origin)
            || origin.Scheme != Uri.UriSchemeHttps || origin.Host.Length == 0
            || origin.AbsolutePath != "/" || origin.UserInfo.Length != 0 || origin.Query.Length != 0
            || origin.Fragment.Length != 0
            || section["PublicOrigin"]?.TrimEnd('/') != origin.GetLeftPart(UriPartial.Authority))
            throw new InvalidOperationException("Configure PublicOrigin com a origem HTTPS da autenticação Google.");

        var upstreamHost = section["UpstreamHost"];
        if (upstreamHost is not null && (Uri.CheckHostName(upstreamHost) != UriHostNameType.Dns
            || !upstreamHost.Contains('.') || upstreamHost.Contains('*')))
            throw new InvalidOperationException("Configure UpstreamHost com o nome DNS do destino do proxy.");

        return new(origin, clientId, secret, upstreamHost, linking, linkedLogin);
    }

    private static bool IsCredential(string? value) =>
        !string.IsNullOrWhiteSpace(value) && !value.Any(char.IsWhiteSpace) && !value.Any(char.IsControl);

    private static bool ReadFlag(IConfigurationSection section, string key)
    {
        if (section[key] is not { } value)
            return false;
        if (bool.TryParse(value, out var flag))
            return flag;
        throw new InvalidOperationException($"Configure Authentication:Google:{key} como verdadeiro ou falso.");
    }

    internal void Configure(WebApplicationBuilder builder)
    {
        if (origin is null)
            return;

        // Hosting request-start logs include the raw query string of the OAuth callback.
        builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
        builder.Logging.AddFilter("Microsoft.AspNetCore.Authentication.OpenIdConnect", LogLevel.None);
        if (linkingEnabled || linkedLoginEnabled)
            builder.Services.AddScoped<GoogleCustomerAccounts>();

        builder.Services.AddAuthentication()
            .AddCookie(ExternalScheme, options =>
            {
                options.Cookie.Name = "__Secure-Xaquiamuni.GoogleTemporary";
                options.Cookie.Path = Complete;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.ExpireTimeSpan = AttemptLifetime;
                options.SlidingExpiration = false;
            })
            .AddOpenIdConnect(Scheme, options =>
            {
                options.Authority = Authority;
                options.ClientId = clientId!;
                options.ClientSecret = clientSecret!;
                options.CallbackPath = Callback;
                options.SignInScheme = ExternalScheme;
                options.ResponseType = OpenIdConnectResponseType.Code;
                options.ResponseMode = OpenIdConnectResponseMode.Query;
                options.PushedAuthorizationBehavior = PushedAuthorizationBehavior.Disable;
                options.UsePkce = true;
                options.SaveTokens = false;
                options.MapInboundClaims = false;
                options.GetClaimsFromUserInfoEndpoint = false;
                options.BackchannelHttpHandler = new GoogleBackchannel();
                options.BackchannelTimeout = TimeSpan.FromSeconds(5);
                options.RemoteAuthenticationTimeout = AttemptLifetime;
                options.ProtocolValidator.RequireNonce = true;
                options.ProtocolValidator.NonceLifetime = AttemptLifetime;
                options.CorrelationCookie.Name = "__Secure-Xaquiamuni.GoogleCorrelation.";
                options.NonceCookie.Name = "__Secure-Xaquiamuni.GoogleNonce.";
                options.Scope.Clear();
                options.Scope.Add("openid");
                options.Scope.Add("email");
                options.Scope.Add("profile");
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuers = [Authority, "accounts.google.com"],
                    ValidAudience = clientId,
                    IgnoreTrailingSlashWhenValidatingAudience = false,
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    RequireSignedTokens = true,
                    ValidateIssuerSigningKey = true,
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
                options.Events = new OpenIdConnectEvents
                {
                    OnRedirectToIdentityProvider = context =>
                    {
                        context.ProtocolMessage.RedirectUri = new Uri(origin, Callback).AbsoluteUri;
                        if (context.Properties.Items.ContainsKey(GoogleCustomerAccounts.Purpose))
                            context.ProtocolMessage.Prompt = "select_account";
                        return Task.CompletedTask;
                    },
                    OnTokenValidated = context =>
                    {
                        var azp = context.Principal!.FindAll("azp").Select(claim => claim.Value).ToArray();
                        var multipleAudiences = context.Principal.FindAll("aud").Skip(1).Any();
                        var subjects = context.Principal.FindAll("sub").ToArray();
                        if (subjects.Length != 1 || string.IsNullOrWhiteSpace(subjects[0].Value)
                            || azp.Length > 1 || (multipleAudiences && azp.Length != 1)
                            || (azp.Length == 1 && azp[0] != clientId))
                            context.Fail("Identidade externa inválida.");

                        return Task.CompletedTask;
                    },
                    OnTicketReceived = async context =>
                    {
                        var claims = context.Principal!.Claims
                            .Where(claim => claim.Type is "sub" or "email" or "email_verified" or "name");
                        context.Principal = new ClaimsPrincipal(new ClaimsIdentity(claims, ExternalScheme));
                        if (!context.Properties!.Items.TryGetValue(GoogleCustomerAccounts.Purpose, out var purpose))
                            return;

                        context.HandleResponse();
                        await context.HttpContext.SignOutAsync(ExternalScheme);
                        var result = await CompleteAccountFlow(context, purpose);
                        await result.ExecuteAsync(context.HttpContext);
                    },
                    OnAccessDenied = context =>
                    {
                        context.HandleResponse();
                        return FinishFailure(context.HttpContext, StatusCodes.Status400BadRequest);
                    },
                    OnRemoteFailure = context =>
                    {
                        context.HandleResponse();
                        var status = IsUnavailable(context.Failure)
                            ? StatusCodes.Status503ServiceUnavailable : StatusCodes.Status400BadRequest;
                        return FinishFailure(context.HttpContext, status);
                    }
                };
            });
    }

    internal void ProtectCallback(WebApplication app)
    {
        if (origin is null)
            return;

        app.Use(async (context, next) =>
        {
            var path = context.Request.Path;
            if (!path.StartsWithSegments("/api/auth/google", StringComparison.OrdinalIgnoreCase))
            {
                await next(context);
                return;
            }

            context.Response.Headers.CacheControl = "no-store";
            context.Response.Headers["Referrer-Policy"] = "no-referrer";
            if (!context.Request.IsHttps
                || (!string.Equals(context.Request.Host.Value, origin.Authority, StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(context.Request.Host.Value, upstreamHost, StringComparison.OrdinalIgnoreCase))
                || context.Request.PathBase.HasValue
                || (path.Equals(Callback, StringComparison.OrdinalIgnoreCase) && !HttpMethods.IsGet(context.Request.Method)))
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }
            await next(context);
        });
    }

    internal void MapEndpoints(WebApplication app)
    {
        if (origin is null)
            return;

        app.MapPost(Start, async (HttpContext context) =>
        {
            if (!linkedLoginEnabled && linkingEnabled)
                return Results.NotFound();

            var destination = context.Request.Query["returnUrl"];
            if (destination.Count > 1 || (destination.Count == 1 && !ReturnPaths.Contains(destination[0]!)))
                return Results.BadRequest();

            var properties = new AuthenticationProperties { RedirectUri = Complete };
            properties.Items[ReturnKey] = destination.Count == 0 ? "/" : destination[0];
            if (linkedLoginEnabled)
                properties.Items[GoogleCustomerAccounts.Purpose] = GoogleCustomerAccounts.Login;
            return await ChallengeAsync(context, properties);
        }).AllowAnonymous().RequireXaquiamuniAntiforgery();

        if (linkingEnabled)
        {
            app.MapPost(LinkStart, async (HttpContext context, GoogleCustomerAccounts accounts) =>
            {
                if (context.User.Identity?.IsAuthenticated != true)
                    return Results.Unauthorized();
                if (!context.Request.HasFormContentType
                    || context.Request.ContentType?.StartsWith("application/x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase) != true)
                    return Results.BadRequest();
                var form = await context.Request.ReadFormAsync(context.RequestAborted);
                var password = form["password"];
                if (password.Count != 1 || password[0] is not { Length: > 0 and <= 1024 } secret)
                    return Results.BadRequest();

                var properties = new AuthenticationProperties { RedirectUri = Complete };
                try
                {
                    var rejected = await accounts.AuthorizeLink(context, secret, properties);
                    return rejected ?? await ChallengeAsync(context, properties);
                }
                catch (Exception failure) when (failure is SqlException or DbUpdateException)
                {
                    return AccountPersistenceFailure(context);
                }
            }).RequireRateLimiting(ResendConfirmationEmailRateLimiting.GoogleLinkPolicyName)
                .RequireXaquiamuniAntiforgery();
        }

        app.MapGet(Complete, async (HttpContext context) =>
        {
            var ticket = await context.AuthenticateAsync(ExternalScheme);
            await context.SignOutAsync(ExternalScheme);
            if (!ticket.Succeeded || ticket.Properties?.Items.TryGetValue(ReturnKey, out var destination) != true
                || destination is null || !ReturnPaths.Contains(destination))
                return Results.BadRequest();

            return Results.LocalRedirect(destination);
        }).AllowAnonymous();
    }

    private async Task<IResult> CompleteAccountFlow(TicketReceivedContext context, string? purpose)
    {
        var http = context.HttpContext;
        try
        {
            if (purpose == GoogleCustomerAccounts.Link && linkingEnabled)
                return await http.RequestServices.GetRequiredService<GoogleCustomerAccounts>()
                    .CompleteLink(http, context.Principal!, context.Properties!);

            if (purpose == GoogleCustomerAccounts.Login && linkedLoginEnabled
                && context.Properties!.Items.TryGetValue(ReturnKey, out var destination)
                && destination is not null && ReturnPaths.Contains(destination))
                return await http.RequestServices.GetRequiredService<GoogleCustomerAccounts>()
                    .SignInLinked(http, context.Principal!, destination);
        }
        catch (Exception failure) when (failure is SqlException or DbUpdateException)
        {
            return AccountPersistenceFailure(http);
        }

        return Results.BadRequest();
    }

    private static IResult AccountPersistenceFailure(HttpContext context)
    {
        context.RequestServices.GetRequiredService<ILogger<GoogleAuthentication>>()
            .LogWarning("Não foi possível concluir uma operação de conta com autenticação externa.");
        return Results.StatusCode(StatusCodes.Status500InternalServerError);
    }

    private static async Task<IResult> ChallengeAsync(HttpContext context, AuthenticationProperties properties)
    {
        try
        {
            await context.ChallengeAsync(Scheme, properties);
        }
        catch (Exception failure) when (IsUnavailable(failure))
        {
            await FinishFailure(context, StatusCodes.Status503ServiceUnavailable);
        }
        return Results.Empty;
    }

    private static bool IsUnavailable(Exception? failure)
    {
        for (; failure is not null; failure = failure.InnerException)
            if (failure is HttpRequestException or IOException or OperationCanceledException or TimeoutException)
                return true;
        return false;
    }

    private static Task FinishFailure(HttpContext context, int status)
    {
        var logger = context.RequestServices.GetRequiredService<ILogger<GoogleAuthentication>>();
        if (status == StatusCodes.Status503ServiceUnavailable)
            logger.LogWarning("Provedor de autenticação externa indisponível.");
        context.Response.StatusCode = status;
        return context.SignOutAsync(ExternalScheme);
    }

    private sealed class GoogleBackchannel() : DelegatingHandler(new HttpClientHandler { AllowAutoRedirect = false })
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var response = await base.SendAsync(request, ct);
            if ((int)response.StatusCode < 500 && response.StatusCode != System.Net.HttpStatusCode.TooManyRequests)
                return response;

            var status = response.StatusCode;
            response.Dispose();
            throw new HttpRequestException("Provedor de autenticação externa indisponível.", null, status);
        }
    }
}
