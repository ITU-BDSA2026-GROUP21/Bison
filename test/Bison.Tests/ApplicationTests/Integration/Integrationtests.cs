using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using NUnit.Framework.Internal;

namespace Bison.Tests.ApplicationTests.Integration;

public class IntegrationTests : IntegrationFixture
{
    [Test]
    public async Task Repository_Can_Get_Observations()
    {
        // Arrange
        await using var scope = CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IObservationRepository>();

        // Act - REMEMBER TO AWAIT ASYNC METHODS
        var observations = await repository.GetAllObservations();

        // Assert
        NUnit.Framework.Assert.That(observations, Is.Not.Empty);
    }
}