using NUnit.Framework;
using NUnit.Framework.Internal;
using System.Text.RegularExpressions;

namespace Bison.Tests.ApplicationTests.E2E;

public class E2ETest : E2EFixture
{
    [Test]
    public async Task Page_Title_Is_Bison_On_Public_Timeline()
    {
        await Page.GotoAsync($"{BaseUrl}/obs");

        await Expect(Page).ToHaveTitleAsync(new Regex("Bison"));
    }

    [Test]
    public async Task Observations_Visible_On_Public_Timeline()
    {
        await Page.GotoAsync($"{BaseUrl}/obs");

        var observations = Page.Locator("ul.observations li");

        await Expect(observations.First).ToBeVisibleAsync();
    }

    // [Test]
    // public async Task User_Can_Be_Created()
    // {
    //     await Page.GotoAsync($"{BaseUrl}/Identity/Account/Register");

    //     var testUsername = "Test";
    //     var testEmail = "test@test.com";
    //     var testPassword = "123456789";

    //     var userNameInput = "";
    // }
}