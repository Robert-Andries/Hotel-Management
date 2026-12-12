using System.Net;
using FluentAssertions;

namespace HM.Tests.IntegrationTests.Presentation.WebUI;

public class HomeControllerTests : BaseWebUiTest
{
    public HomeControllerTests(WebUiTestWebAppFactory factory) : base(factory)
    {
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Home/Index")]
    [InlineData("/Home/Privacy")]
    [InlineData("/Home/TermsAndConditions")]
    [InlineData("/Home/AboutUs")]
    public async Task Should_RenderPage(string url)
    {
        // Act
        var (status, html) = await GetAsync(url);

        // Assert
        status.Should().Be(HttpStatusCode.OK);
        html.Should().Contain("<html");
    }

    [Fact]
    public async Task Should_ReturnNotFound_When_PageDoesNotExist()
    {
        // Act
        var (status, _) = await GetAsync("/Home/DoesNotExist");

        // Assert
        status.Should().Be(HttpStatusCode.NotFound);
    }
}
