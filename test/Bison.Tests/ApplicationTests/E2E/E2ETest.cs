using NUnit.Framework;
using System.Text.RegularExpressions;

namespace Bison.Tests.ApplicationTests.E2E;

public class E2ETest : E2EFixture
{
    [Test]
    public async Task PageTitle()
    {
        await Page.GotoAsync($"{BaseUrl}/obs");

        await Expect(Page).ToHaveTitleAsync(new Regex("Bison"));
    }
}