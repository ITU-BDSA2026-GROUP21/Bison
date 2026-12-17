using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Identity;
using Bison.Core.Models;
using NUnit.Framework;
using Assert = NUnit.Framework.Assert; // This makes sure that the Assert symbol cannot be confused for the XUnit version of the symbol
using Microsoft.EntityFrameworkCore; // Needed for getting seeded authors, since they can't be retrieved through normal means
using Bison.Core;

namespace Bison.Tests.ApplicationTests.Integration;

public class ObservationServiceTests : IntegrationFixture
{
    const string observationText = "A grey heron by the lake.";
    const string testAuthorUsername = "Test";
    const string greyHeronId = "MSTSNM:Arter:c28811f4-f785-ea11-aa77-501ac539d1ea";
    const string whiteHeronId = "MSTSNM:Arter:c18811f4-f785-ea11-aa77-501ac539d1ea";

    [Test]
    public async Task PostObservation_Round_Trip_Test() // This test confirms that all of the values of the posted observation match the returned DTO when it's retrieved
    {
        // Arrange - Create scope, get services, author, and the taxon to be used
        await using var scope = CreateScope();

        var observationService = scope.ServiceProvider.GetRequiredService<IObservationService>();
        var taxonRepository = scope.ServiceProvider.GetRequiredService<ITaxonRepository>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Author>>();

        // Get test author and make sure they exist
        var author = await userManager.FindByNameAsync(testAuthorUsername);
        Assert.That(author, Is.Not.Null);

        // Get test taxon and make sure it exists
        var taxon = await taxonRepository.GetTaxonByDwcId("MSTSNM:Arter:c28811f4-f785-ea11-aa77-501ac539d1ea");
        Assert.That(taxon, Is.Not.Null);

        // Act - Post the observation
        var returnedId = await observationService.PostObservation(observationText, author, taxon.dwc_TaxonID);

        // Get a new scope to verify for assertions
        await using var verificationScope = CreateScope();

        var verificationService = verificationScope.ServiceProvider.GetRequiredService<IObservationService>(); // Get a new service for verification

        var testObservation = await verificationService.GetObservationById(returnedId);

        // Assert that values of retrieved observation match the ones used to create and post it
        Assert.That(testObservation, Is.Not.Null);
        Assert.That(testObservation.Id, Is.EqualTo(returnedId));
        Assert.That(testObservation.Text, Is.EqualTo(observationText));
        Assert.That(testObservation.Username, Is.EqualTo(author.UserName));
        Assert.That(testObservation.DwcTaxonId, Is.EqualTo(taxon.dwc_TaxonID));
        Assert.That(testObservation.TaxonVernacularName, Is.EqualTo(taxon.VernacularName));
    }

    [Test]
    public async Task PostComment_Comment_Association_And_Information_Is_Correct() // This test confirms that a comment is associated with the correct observation, and that its content and author are correct
    {
        // Arrange - Create scope and get services
        await using var scope = CreateScope();

        var observationService = scope.ServiceProvider.GetRequiredService<IObservationService>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Author>>();

        //Get test author and one of the seeded authors
        var author1 = await userManager.FindByNameAsync(testAuthorUsername);
        Assert.That(author1, Is.Not.Null);

        var author2 = await userManager.Users.FirstOrDefaultAsync(a => a.UserName == "Roger Histand");
        Assert.That(author2, Is.Not.Null);

        // Post two observations using author1
        var returnedObservationId1 = await observationService.PostObservation("First Observation Text", author1, null);
        var returnedObservationId2 = await observationService.PostObservation("Second Observation Text", author1, null);

        // Act
        // Post a comment on the first observation using author2
        var returnedCommentId = await observationService.PostComment("Comment Text", author2, returnedObservationId1);

        // Create verification scope and get new verification service
        await using var verificationScope = CreateScope();

        var verificationService = verificationScope.ServiceProvider.GetRequiredService<IObservationService>(); // Get a new service for verification

        var firstObservationComments = await verificationService.GetComments(returnedObservationId1, 1); // Get comments of the first observation
        var secondObservationComments = await verificationService.GetComments(returnedObservationId2, 1); // Get comments of the second observation

        // Assert
        Assert.That(firstObservationComments, Has.Count.EqualTo(1));
        Assert.That(secondObservationComments, Is.Empty);
        Assert.That(firstObservationComments[0].Text, Is.EqualTo("Comment Text"));
        Assert.That(firstObservationComments[0].Username, Is.EqualTo(author2.UserName));
    }

    [Test]
    public async Task PostProposal_ValidTaxon_PreservesParentAndProposedTaxon()
    {
        // Arrange - Create an observation and get a different author for the proposal
        await using var scope = CreateScope();
        var observationService = scope.ServiceProvider.GetRequiredService<IObservationService>();
        var setupContext = scope.ServiceProvider.GetRequiredService<BisonDBContext>();
        var author1 = await setupContext.Authors.SingleAsync(a => a.UserName == "Test");
        var author2 = await setupContext.Authors.SingleAsync(a => a.UserName == "Roger Histand");
        var observationId = await observationService.PostObservation("A heron near the lake", author1, greyHeronId);
        const string proposalText = "Could it be a great egret?";

        // Act
        var returnedId = await observationService.PostProposal(proposalText, author2, observationId, whiteHeronId);

        // Assert - Retrieve the proposal and its parent in a new scope
        await using var verificationScope = CreateScope();
        var verificationService = verificationScope.ServiceProvider.GetRequiredService<IObservationService>();
        var proposals = await verificationService.GetProposals(observationId, 1);
        var observation = await verificationService.GetObservationById(observationId);

        Assert.That(proposals, Has.Count.EqualTo(1));
        Assert.That(proposals[0].Id, Is.EqualTo(returnedId));
        Assert.That(proposals[0].Username, Is.EqualTo(author2.UserName));
        Assert.That(proposals[0].Text, Is.EqualTo(proposalText));
        Assert.That(proposals[0].DwcTaxonId, Is.EqualTo(whiteHeronId));
        Assert.That(observation, Is.Not.Null);
        Assert.That(observation!.DwcTaxonId, Is.EqualTo(greyHeronId));
    }
}