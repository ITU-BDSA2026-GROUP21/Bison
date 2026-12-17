using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Assert = NUnit.Framework.Assert;
using Bison.Core;
using Microsoft.EntityFrameworkCore;

namespace Bison.Tests.ApplicationTests.Integration;

public class AccountDeletionTests : IntegrationFixture
{
    const string greyHeronId = "MSTSNM:Arter:c28811f4-f785-ea11-aa77-501ac539d1ea";
    const string whiteHeronId = "MSTSNM:Arter:c18811f4-f785-ea11-aa77-501ac539d1ea";

    [Test]
    public async Task DeleteFullByAuthor_SharedThread_PreservesOtherAuthorsContent() // This test checks if only the deleted user's content on an observation is deleted, not the content of other users.
    {
        // Arrange - Two authors reply to a third author's observation
        await using var scope = CreateScope();
        var observationService = scope.ServiceProvider.GetRequiredService<IObservationService>();
        var setupContext = scope.ServiceProvider.GetRequiredService<BisonDBContext>();
        var author1 = await setupContext.Authors.SingleAsync(a => a.UserName == "Test");
        var author2 = await setupContext.Authors.SingleAsync(a => a.UserName == "Roger Histand");
        var author3 = await setupContext.Authors.SingleAsync(a => a.UserName == "Luanna Muro");
        var observationId = await observationService.PostObservation("Shared thread", author2, greyHeronId);
        var deletedCommentId = await observationService.PostComment("First reply", author1, observationId);
        var deletedProposalId = await observationService.PostProposal("First proposal", author1, observationId, whiteHeronId);
        var keptCommentId = await observationService.PostComment("Second reply", author3, observationId);
        var keptProposalId = await observationService.PostProposal("Second proposal", author3, observationId, whiteHeronId);

        // Act
        await using var deletionScope = CreateScope();
        var deletionService = deletionScope.ServiceProvider.GetRequiredService<IObservationService>();
        await deletionService.DeleteFullByAuthor(author1.UserName!);

        // Assert - Check that the other author's replies still belong to the same observation
        await using var verificationScope = CreateScope();
        var context = verificationScope.ServiceProvider.GetRequiredService<BisonDBContext>();
        Assert.That(await context.Authors.AnyAsync(a => a.Id == author1.Id), Is.False);
        Assert.That(await context.Posts.AnyAsync(p => p.PostId == deletedCommentId || p.PostId == deletedProposalId), Is.False);
        Assert.That(await context.Observations.AnyAsync(o => o.PostId == observationId && o.Author.Id == author2.Id), Is.True);
        Assert.That(await context.Comments.AnyAsync(c => c.PostId == keptCommentId &&
            c.Author.Id == author3.Id && c.Observation.PostId == observationId), Is.True);
        Assert.That(await context.Proposals.AnyAsync(p => p.PostId == keptProposalId &&
            p.Author.Id == author3.Id && p.Observation.PostId == observationId), Is.True);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task DeleteAuthor_BothModes_RemoveOnlyDeletedUsersVotes(bool fullDelete) // This test checks that only the deleted user's votes are removed from a post, on both full and partial deletion.
    {
        // Arrange - Both users vote on an observation and a proposal that will survive deletion
        await using var scope = CreateScope();
        var observationService = scope.ServiceProvider.GetRequiredService<IObservationService>();
        var setupContext = scope.ServiceProvider.GetRequiredService<BisonDBContext>();
        var author1 = await setupContext.Authors.SingleAsync(a => a.UserName == "Test");
        var author2 = await setupContext.Authors.SingleAsync(a => a.UserName == "Roger Histand");
        var owner = await setupContext.Authors.SingleAsync(a => a.UserName == "Luanna Muro");
        var proposer = await setupContext.Authors.SingleAsync(a => a.UserName == "Wendell Ballan");
        var observationId = await observationService.PostObservation("Bird sighting", owner, greyHeronId);
        var proposalId = await observationService.PostProposal("White bird", proposer, observationId, whiteHeronId);

        foreach (var voter in new[] { author1, author2 })
        {
            Assert.That(await observationService.AddUpvoteToObservation(voter, observationId), Is.True);
            Assert.That(await observationService.AddUpvoteToProposal(voter, proposalId), Is.True);
        }

        await using var deletionScope = CreateScope();
        var deletionService = deletionScope.ServiceProvider.GetRequiredService<IObservationService>();
        Assert.That(await deletionService.GetObservationUpvotes(observationId), Is.EqualTo(2));
        Assert.That(await deletionService.GetProposalUpvotes(proposalId), Is.EqualTo(2));

        // Act
        if (fullDelete)
            await deletionService.DeleteFullByAuthor(author1.UserName!);
        else
            await deletionService.DeletePartialByAuthor(author1.UserName!);

        // Assert - Only the second user's vote should remain on each post
        await using var verificationScope = CreateScope();
        var repository = verificationScope.ServiceProvider.GetRequiredService<IObservationRepository>();
        var context = verificationScope.ServiceProvider.GetRequiredService<BisonDBContext>();
        var observationVoters = await repository.GetObservationUpVotes(observationId);
        var proposalVoters = await repository.GetProposalUpVotes(proposalId);

        Assert.That(await context.Authors.AnyAsync(a => a.Id == author1.Id), Is.False);
        Assert.That(observationVoters.Select(a => a.Id), Is.EqualTo(new[] { author2.Id }));
        Assert.That(proposalVoters.Select(a => a.Id), Is.EqualTo(new[] { author2.Id }));
    }
}
