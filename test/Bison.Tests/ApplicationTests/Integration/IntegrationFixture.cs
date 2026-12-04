using NUnit.Framework;
using Microsoft.Extensions.DependencyInjection;

namespace Bison.Tests.ApplicationTests.Integration;

// This abstract class is the fixture used for the integration tests. It sets up a bison application before each test,
// and shuts it down afterwards. This is to protect test executions from interfering with each other, 
// but they'll still need to be run sequentially, since the port that the application will run on can only accomodate one application
// at a time.
public abstract class IntegrationFixture
{
    protected BisonAppForTesting Application = null!;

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

    // Creates a scope, so that specific services can be reached during tests.
    protected AsyncServiceScope CreateScope()
    {
        return Application.CreateScope();
    }
}