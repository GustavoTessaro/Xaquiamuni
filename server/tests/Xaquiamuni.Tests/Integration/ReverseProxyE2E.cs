using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace Xaquiamuni.Tests.Integration;

internal sealed class ReverseProxyE2E(WebApplication app, HttpClient upstream) : IAsyncDisposable
{
    internal string Origin => app.Urls.Single().Replace("127.0.0.1", "localhost", StringComparison.Ordinal);

    internal static async Task<ReverseProxyE2E> StartAsync(HostE2ECompra backend)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.ConfigureKestrel(options =>
            options.Listen(IPAddress.Loopback, 0, listen => listen.UseHttps(backend.Certificate)));
        var app = builder.Build();
        var upstream = new HttpClient(new HttpClientHandler
        {
            AllowAutoRedirect = false, UseCookies = false, UseProxy = false,
            ServerCertificateCustomValidationCallback = (_, certificate, _, _) =>
                certificate is not null && certificate.RawData.AsSpan().SequenceEqual(backend.Certificate.RawData),
        }) { BaseAddress = new(backend.Origin) };

        app.Run(async context =>
        {
            var request = context.Request;
            var target = upstream.BaseAddress!.GetLeftPart(UriPartial.Authority)
                + request.Path.ToUriComponent() + request.QueryString.ToUriComponent();
            using var outgoing = new HttpRequestMessage(new HttpMethod(request.Method), target);
            if (request.ContentLength is > 0 || request.Headers.ContainsKey("Transfer-Encoding"))
                outgoing.Content = new StreamContent(request.Body);
            foreach (var header in request.Headers)
            {
                if (header.Key.Equals("Host", StringComparison.OrdinalIgnoreCase)
                    || header.Key.StartsWith("X-Forwarded-", StringComparison.OrdinalIgnoreCase)
                    || IsHopHeader(header.Key))
                    continue;
                if (!outgoing.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray()))
                    outgoing.Content?.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray());
            }

            using var incoming = await upstream.SendAsync(outgoing, HttpCompletionOption.ResponseHeadersRead, context.RequestAborted);
            context.Response.StatusCode = (int)incoming.StatusCode;
            CopyHeaders(context.Response, incoming.Headers);
            CopyHeaders(context.Response, incoming.Content.Headers);
            await incoming.Content.CopyToAsync(context.Response.Body, context.RequestAborted);
        });

        try
        {
            await app.StartAsync();
            return new(app, upstream);
        }
        catch
        {
            upstream.Dispose();
            await app.DisposeAsync();
            throw;
        }
    }

    private static void CopyHeaders(HttpResponse response, HttpHeaders headers)
    {
        foreach (var header in headers)
            if (!IsHopHeader(header.Key))
                response.Headers.Append(header.Key, header.Value.ToArray());
    }

    private static bool IsHopHeader(string name) =>
        name.Equals("Connection", StringComparison.OrdinalIgnoreCase)
        || name.Equals("Transfer-Encoding", StringComparison.OrdinalIgnoreCase)
        || name.Equals("Keep-Alive", StringComparison.OrdinalIgnoreCase)
        || name.Equals("Upgrade", StringComparison.OrdinalIgnoreCase)
        || name.Equals("TE", StringComparison.OrdinalIgnoreCase)
        || name.Equals("Trailer", StringComparison.OrdinalIgnoreCase)
        || name.StartsWith("Proxy-", StringComparison.OrdinalIgnoreCase);

    public async ValueTask DisposeAsync()
    {
        try { await app.DisposeAsync(); }
        finally { upstream.Dispose(); }
    }
}
