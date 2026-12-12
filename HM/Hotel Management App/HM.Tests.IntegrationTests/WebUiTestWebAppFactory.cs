namespace HM.Tests.IntegrationTests;

/// <summary>
///     Factory for tests that send HTTP requests to the web UI.
///     Every HTTP request runs in its own DI scope, so all scopes must share one InMemory database:
///     otherwise data seeded by the test would not be visible to the request.
/// </summary>
public class WebUiTestWebAppFactory : IntegrationTestWebAppFactory
{
    private readonly string _databaseName = $"WebUi_{Guid.NewGuid()}";

    protected override string GetDatabaseName()
    {
        return _databaseName;
    }
}
