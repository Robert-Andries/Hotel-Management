using System.Net;
using HM.Infrastructure.Repositories;
using MediatR;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace HM.Tests.IntegrationTests;

/// <summary>
///     Base class for tests that call the web UI over HTTP, through the full ASP.NET Core pipeline
///     (routing, model binding, controllers and Razor views).
/// </summary>
public abstract class BaseWebUiTest : IClassFixture<WebUiTestWebAppFactory>
{
    protected readonly HttpClient Client;
    protected readonly ApplicationDbContext DbContext;
    protected readonly ISender Sender;

    protected BaseWebUiTest(WebUiTestWebAppFactory factory)
    {
        Client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var scope = factory.Services.CreateScope();
        Sender = scope.ServiceProvider.GetRequiredService<ISender>();
        DbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    }

    protected async Task<(HttpStatusCode Status, string Html)> GetAsync(string url)
    {
        var response = await Client.GetAsync(url);
        return (response.StatusCode, await ReadHtmlAsync(response));
    }

    protected async Task<(HttpStatusCode Status, string Html)> PostFormAsync(string url,
        Dictionary<string, string> form)
    {
        var response = await Client.PostAsync(url, new FormUrlEncodedContent(form));
        return (response.StatusCode, await ReadHtmlAsync(response));
    }

    protected static string Date(DateOnly date)
    {
        return date.ToString("yyyy-MM-dd");
    }

    private static async Task<string> ReadHtmlAsync(HttpResponseMessage response)
    {
        // Razor HTML-encodes text (e.g. apostrophes), decode it so assertions can use plain strings
        return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
    }
}
