using NUnit.Framework;
using NUnit.Framework.Internal;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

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

    [Test]
    public async Task User_Can_Post_Observation()
    {
        //We use the fixture method to login
        await LoginAsTestUser();

        //Access the public timeline page to click 'Post observation'
        await Page.GotoAsync($"{BaseUrl}/obs");

        await Page.GetByRole(AriaRole.Link, new() { Name = "Post observation" }).ClickAsync();

        //Fill out the observation 
        await Page.GetByLabel("Write what you have seen:").FillAsync("I saw a large heron outside ITU");

        await Page.Locator("[name='Input.TaxonId']").SelectOptionAsync(new SelectOptionValue { Label = "Hejrer" });

        //Share the observation
        await Page.GetByRole(AriaRole.Button, new() { Name = "Share" }).ClickAsync();

        await Expect(Page).ToHaveURLAsync($"{BaseUrl}/obs");
    }

    [Test]
    public async Task User_Can_Post_Comment()
    {
        //We use the fixture login method to login 
        await LoginAsTestUser();

        //We access an observation so we can comment it
        await Page.GotoAsync($"{BaseUrl}/ob/1");

        //Write comment and share it
        var comment = "I also saw the heron. It was standing very still";

        await Page.GetByLabel("Leave a comment:").FillAsync(comment);

        await Page.Locator("form.commentbox").GetByRole(AriaRole.Button, new() { Name = "Share" }).ClickAsync();

        //Check that the list of comments contains the new comment
        //await Expect(Page.Locator("#commentlist")).ToContainTextAsync(comment);
        await Expect(Page).ToHaveURLAsync($"{BaseUrl}/ob/1");
    }

    [Test]
    public async Task User_Can_Post_Proposal()
    {
        //Login as the test user
        await LoginAsTestUser();

        //Access an observation so we can post a proposal to it
        await Page.GotoAsync($"{BaseUrl}/ob/1");

        //Write proposal and share it
        var proposal = "Are you sure it is not a silver heron";

        await Page.GetByLabel("Make a proposal:").FillAsync(proposal);

        await Page.Locator("[name='Input.TaxonId']").SelectOptionAsync(new SelectOptionValue { Label = "Sølvhejre" });

        await Page.Locator("form.proposalBox").GetByRole(AriaRole.Button, new() { Name = "Share" }).ClickAsync();

        //Check that the list of proposals contain the new proposal
        //await Expect(Page.Locator("#proposallist")).ToContainTextAsync(proposal);
        await Expect(Page).ToHaveURLAsync($"{BaseUrl}/ob/1");
    }
}