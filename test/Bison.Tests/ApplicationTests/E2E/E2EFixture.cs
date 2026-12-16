using NUnit.Framework;
using Microsoft.Playwright.NUnit;
using Microsoft.Playwright;
using Microsoft.Extensions.DependencyInjection;

namespace Bison.Tests.ApplicationTests.E2E;

// This abstract class is the fixture used for the E2E tests. It sets up a bison application before each test,
// and shuts it down afterwards. This is to protect test executions from interfering with each other, 
// but they'll still need to be run sequentially, since the port that the application will run on can only accomodate one application
// at a time.
// The difference between them is that this fixture inherits from PageTest, so the playwright features can be used, 
// and this also exposes the BaseUrl 
public abstract class E2EFixture : PageTest
{
    protected BisonAppForTesting Application = null!;

    protected string BaseUrl => Application.BaseUrl; // Expose the BaseUrl from the application as a field here, since it'll be use

    [SetUp]
    public async Task StartApplication()
    {
        Application = new BisonAppForTesting();
        await Application.StartApplication();
    }

    [TearDown]
    public async Task StopApplication()
    {
        await Application.StopApplication();
    }

    // Creates a scope, so that specific services can be reached during tests. Maybe not as useful here as in the integration fixture, 
    // but we've included it anyway.
    protected AsyncServiceScope CreateScope()
    {
        return Application.CreateScope();
    }

    protected async Task LoginAsTestUser()
    {
        await Page.GotoAsync($"{BaseUrl}/Identity/Account/Login");

        await Page.GetByLabel("Email").FillAsync("test@test.com");
        await Page.GetByLabel("Password").FillAsync("123456789");

        await Page.GetByRole(AriaRole.Button, new() { Name = "Log in" }).ClickAsync();

        // Verify successful login by checking that the Logout link appears.
        await Expect(Page.GetByRole(AriaRole.Link, new() { Name = "Logout [Test]" }))
            .ToBeVisibleAsync();
    }
}