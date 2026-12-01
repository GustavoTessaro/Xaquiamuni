using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Xaquiamuni.Tests;

public sealed class SpaHostingTests
{
    [Fact]
    public async Task ServesSpaRoutesWithoutCapturingApiOrHealthPaths()
    {
        var webRoot = Directory.CreateTempSubdirectory("xaquiamuni-spa-");
        try
        {
            await File.WriteAllTextAsync(
                Path.Combine(webRoot.FullName, "index.html"),
                "<!doctype html><html><body>synthetic-spa</body></html>");

            using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.UseWebRoot(webRoot.FullName);
                builder.ConfigureAppConfiguration((_, configuration) =>
                    configuration.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:SqlServer"] = string.Empty
                    }));
            });
            using var client = factory.CreateClient();

            using var root = await client.GetAsync("/");
            Assert.Equal(HttpStatusCode.OK, root.StatusCode);
            Assert.Equal("text/html", root.Content.Headers.ContentType?.MediaType);
            Assert.Contains("no-cache", root.Headers.CacheControl?.ToString());
            Assert.Contains("synthetic-spa", await root.Content.ReadAsStringAsync());

            using var deepLink = await client.GetAsync("/loja/produto/sabonete");
            Assert.Equal(HttpStatusCode.OK, deepLink.StatusCode);
            Assert.Contains("synthetic-spa", await deepLink.Content.ReadAsStringAsync());

            using var unknownApi = await client.GetAsync("/api/nao-mapeada");
            Assert.Equal(HttpStatusCode.NotFound, unknownApi.StatusCode);
            Assert.Contains("private", unknownApi.Headers.CacheControl?.ToString());
            Assert.Contains("no-store", unknownApi.Headers.CacheControl?.ToString());

            using var health = await client.GetAsync("/health");
            Assert.Equal(HttpStatusCode.OK, health.StatusCode);
            Assert.Equal("application/json", health.Content.Headers.ContentType?.MediaType);

            foreach (var healthRoute in new[] { "/health/live", "/health/ready" })
            {
                using var response = await client.GetAsync(healthRoute);
                Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
                Assert.DoesNotContain("synthetic-spa", await response.Content.ReadAsStringAsync());
            }
        }
        finally
        {
            webRoot.Delete(recursive: true);
        }
    }
}
