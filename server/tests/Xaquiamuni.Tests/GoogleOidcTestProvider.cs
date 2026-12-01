using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.IdentityModel.Tokens;

namespace Xaquiamuni.Tests;

// In-process HTTP transport. Every request outside the fake provider fails locally.
internal sealed class GoogleOidcTestProvider : HttpMessageHandler
{
    internal const string Issuer = "https://accounts.google.com";
    internal const string ClientId = "synthetic.apps.googleusercontent.com";
    internal const string ClientSecret = "synthetic-client-secret";
    private const string Code = "synthetic-single-use-code";
    private readonly RSA key = RSA.Create(2048);
    private readonly RSA wrongKey = RSA.Create(2048);
    private readonly string fault;
    private Dictionary<string, string>? authorization;
    private bool redeemed;

    internal GoogleOidcTestProvider(string fault = "") => this.fault = fault;

    internal int ExchangeCount { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Assert.Equal(Issuer, request.RequestUri!.GetLeftPart(UriPartial.Authority));
        switch (request.RequestUri.AbsolutePath)
        {
            case "/.well-known/openid-configuration":
                return Json(new
                {
                    issuer = Issuer,
                    authorization_endpoint = Issuer + "/authorize",
                    token_endpoint = Issuer + "/token",
                    jwks_uri = Issuer + "/keys",
                    response_types_supported = new[] { "code" },
                    subject_types_supported = new[] { "public" },
                    id_token_signing_alg_values_supported = new[] { "RS256" }
                });
            case "/keys":
                var publicKey = key.ExportParameters(false);
                return Json(new { keys = new[] { new {
                    kty = "RSA", kid = "test-key", use = "sig", alg = "RS256",
                    n = Base64UrlEncoder.Encode(publicKey.Modulus!), e = Base64UrlEncoder.Encode(publicKey.Exponent!)
                } } });
            case "/authorize":
                authorization = QueryHelpers.ParseQuery(request.RequestUri.Query)
                    .ToDictionary(pair => pair.Key, pair => pair.Value.ToString(), StringComparer.Ordinal);
                Assert.Equal(ClientId, authorization["client_id"]);
                Assert.Equal("code", authorization["response_type"]);
                Assert.Equal("query", authorization.GetValueOrDefault("response_mode", "query"));
                Assert.Equal("openid email profile", authorization["scope"]);
                Assert.Equal("S256", authorization["code_challenge_method"]);
                Assert.False(authorization.ContainsKey("access_type"));
                Assert.Equal("https://localhost/api/auth/google/callback", authorization["redirect_uri"]);
                Assert.NotEmpty(authorization["nonce"]);
                if (fault == "pkce")
                    authorization["code_challenge"] = new string('a', 43);
                var callback = new Dictionary<string, string?>
                {
                    ["state"] = fault == "state" ? "invalid-state" : authorization["state"]
                };
                callback.Add(fault == "cancel" ? "error" : "code", fault == "cancel" ? "access_denied" : Code);
                return new HttpResponseMessage(HttpStatusCode.Redirect)
                {
                    Headers = { Location = new Uri(QueryHelpers.AddQueryString(authorization["redirect_uri"], callback)) }
                };
            case "/token":
                ExchangeCount++;
                Assert.Equal(HttpMethod.Post, request.Method);
                var form = QueryHelpers.ParseQuery(await request.Content!.ReadAsStringAsync(ct));
                Assert.Equal(ClientSecret, form["client_secret"].ToString());
                Assert.Equal(ClientId, form["client_id"].ToString());
                Assert.Equal("authorization_code", form["grant_type"].ToString());
                Assert.Equal(authorization!["redirect_uri"], form["redirect_uri"].ToString());
                var verifier = form["code_verifier"].ToString();
                Assert.InRange(verifier.Length, 43, 128);
                var challenge = Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
                if (redeemed || form["code"] != Code || challenge != authorization["code_challenge"])
                    return Json(new { error = "invalid_grant" }, HttpStatusCode.BadRequest);
                redeemed = true;
                if (fault == "timeout")
                    await Task.Delay(Timeout.Infinite, ct);
                if (fault == "unavailable")
                    return Json(new { error = "temporarily_unavailable" }, HttpStatusCode.ServiceUnavailable);
                return Json(new { id_token = SignToken(), access_token = "synthetic-access-token", token_type = "Bearer" });
            default:
                throw new InvalidOperationException("Rota fora do provedor de testes.");
        }
    }

    private string SignToken()
    {
        var now = DateTime.UtcNow;
        var claims = new List<Claim>
        {
            new("sub", "synthetic-subject"),
            new("nonce", fault == "nonce" ? "invalid-nonce" : authorization!["nonce"]),
            new("email", "synthetic@example.invalid"),
            new("email_verified", "true", ClaimValueTypes.Boolean),
            new("iat", EpochTime.GetIntDate(now.AddMinutes(-5)).ToString(), ClaimValueTypes.Integer64)
        };
        if (fault is "azp" or "multiple-valid")
            claims.Add(new("azp", fault == "azp" ? "other-client" : ClientId));
        if (fault is "multiple" or "multiple-valid")
            claims.Add(new("aud", "other-client"));
        var signing = new RsaSecurityKey(fault == "signature" ? wrongKey : key) { KeyId = "test-key" };
        var token = new JwtSecurityToken(
            fault == "issuer" ? "https://wrong.example.invalid" : Issuer,
            fault switch { "audience" => "wrong-audience", "audience-slash" => ClientId + "/", _ => ClientId },
            claims,
            now.AddMinutes(-5),
            fault == "expired" ? now.AddMinutes(-2) : now.AddMinutes(3),
            new SigningCredentials(signing, SecurityAlgorithms.RsaSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static HttpResponseMessage Json<T>(T body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = JsonContent.Create(body) };

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            key.Dispose();
            wrongKey.Dispose();
        }
        base.Dispose(disposing);
    }
}
