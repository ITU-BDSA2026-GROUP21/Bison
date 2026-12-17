using Bison.Core;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Bison.Core.Models;
using NUnit.Framework;
using Assert = NUnit.Framework.Assert;

namespace Bison.Tests.ApplicationTests.Integration;

public class RazorRequestTests : IntegrationFixture
{
    const string greyHeronId = "MSTSNM:Arter:c28811f4-f785-ea11-aa77-501ac539d1ea";
    const string whiteHeronId = "MSTSNM:Arter:c18811f4-f785-ea11-aa77-501ac539d1ea";

    const string loginPath = "/Identity/Account/Login";

    [TestCase("/AccountInfo")]
    [TestCase("/PostObservation")]
    public async Task GetProtectedPage_Anonymous_RedirectsToLogin(string path) // This test checks that unauthenticated users are correctly redirected to the login page when trying to access pages where authentication is needed.
    {
        // Arrange - Stop at the first response so we can inspect the redirect
        using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
        var requestUri = new Uri(Application.BaseUrl + path);

        // Act
        using var response = await client.GetAsync(requestUri);

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location, Is.Not.Null);
        var destination = new Uri(requestUri, response.Headers.Location!);
        Assert.That(destination.AbsolutePath, Is.EqualTo(loginPath));
        Assert.That(QueryHelpers.ParseQuery(destination.Query)["ReturnUrl"].ToString(), Is.EqualTo(path));
    }

    [Test]
    public async Task GetAccountInfo_SignedInUser_SeesOnlyOwnAccountData() // This test verifies that a logged-in user can only see their own account information, observations, comments and proposals on the account information page.
    {
        // Arrange - Create a confirmed user in the temporary database with a password just for this test
        await using var scope = CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Author>>();
        var observationService = scope.ServiceProvider.GetRequiredService<IObservationService>();
        var author1 = new Author { UserName = "AccountReader", Email = "reader@example.test", EmailConfirmed = true };
        var password = $"Test-{Guid.NewGuid()}!";
        var result = await userManager.CreateAsync(author1, password);
        Assert.That(result.Succeeded, Is.True, string.Join(", ", result.Errors.Select(e => e.Description)));
        var setupContext = scope.ServiceProvider.GetRequiredService<BisonDBContext>();
        var author2 = await setupContext.Authors.SingleAsync(a => a.UserName == "Test");

        // Each user replies to the other user's observation
        var firstId = await observationService.PostObservation("Reader observation", author1, greyHeronId);
        var secondId = await observationService.PostObservation("Other observation", author2, greyHeronId);
        await observationService.PostComment("Reader comment", author1, secondId);
        await observationService.PostComment("Other comment", author2, firstId);
        await observationService.PostProposal("Reader proposal", author1, secondId, whiteHeronId);
        await observationService.PostProposal("Other proposal", author2, firstId, whiteHeronId);

        // Keep the antiforgery cookie and the login cookie between requests
        using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            BaseAddress = new Uri(Application.BaseUrl)
        };
        await LogIn(client, author1.Email!, password);

        // Act
        using var response = await client.GetAsync("/AccountInfo");
        var page = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

        // Assert - Check the rendered email and all three lists
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(page, Does.Contain(author1.Email!));
        Assert.That(page, Does.Contain("Reader observation"));
        Assert.That(page, Does.Contain("Reader comment"));
        Assert.That(page, Does.Contain("Reader proposal"));
        Assert.That(page, Does.Not.Contain(author2.Email!));
        Assert.That(page, Does.Not.Contain("Other observation"));
        Assert.That(page, Does.Not.Contain("Other comment"));
        Assert.That(page, Does.Not.Contain("Other proposal"));
    }

    private static async Task LogIn(HttpClient client, string email, string password) // Helper method for logging in to the given HTTPClient
    {
        var loginPage = await client.GetStringAsync(loginPath);
        var tokenInput = Regex.Match(loginPage, @"<input\b[^>]*\bname=""__RequestVerificationToken""[^>]*>", RegexOptions.IgnoreCase);
        var token = Regex.Match(tokenInput.Value, @"\bvalue=""([^""]+)""", RegexOptions.IgnoreCase);
        Assert.That(token.Success, Is.True, "Could not read the login form's antiforgery token.");

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Email"] = email,
            ["Input.Password"] = password,
            ["__RequestVerificationToken"] = WebUtility.HtmlDecode(token.Groups[1].Value)
        });
        using var response = await client.PostAsync(loginPath, form);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect), "The login form did not redirect.");
    }
}
