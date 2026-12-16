using Bison.Core;
using Microsoft.CodeAnalysis.Elfie.Serialization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Bison.Tests.Unit;

public class ForgetMeTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly BisonDBContext _context;
    private readonly ObservationRepository _repository;

    public ForgetMeTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<BisonDBContext>()
                        .UseSqlite(_connection).Options;

        _context = new BisonDBContext(options);
        _context.Database.Migrate();
        DbInitializer.SeedDatabase(_context);

        _repository = new ObservationRepository(_context);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task DeletePartialAuthor_KeepsPost_And_DeleteUserInfor()
    {
        //Arrange author (one from DbInitialiser)
        const string author = "Roger Histand";
        int authorPosts = await _context.Posts.CountAsync(p => p.Author.UserName == author);
        int deletedUserPosts = await _context.Posts.CountAsync(p => p.Author.UserName == "Deleted User");
        Assert.True(authorPosts > 0);
        //Assert.True(deletedUserPosts == 0);

        //Act
        await _repository.DeletePartialByAuthor(author);
        _context.ChangeTracker.Clear();

        //Assert
        Assert.False(await _context.Posts.AnyAsync(p => p.Author.UserName == author)); //User has no more post referencing their id
        Assert.False(await _context.Users.AnyAsync(p => p.UserName == author)); //User does no longer exist in the db
        Assert.Equal(deletedUserPosts + authorPosts,
                    await _context.Posts.CountAsync(p => p.Author.UserName == "Deleted User"));


    }

    [Fact]
    public async Task DeleteFullAuthor_EverythingIsDeleted()
    {
        //Arrange author (one from DbInitialiser)
        const string author = "Roger Histand";
        Assert.True(await _context.Users.AnyAsync(p => p.UserName == author) && await _context.Posts.AnyAsync(p => p.Author.UserName == author));
        int deletedUserPosts = await _context.Posts.CountAsync(p => p.Author.UserName == "Deleted User"); //For check later

        //Act
        await _repository.DeleteFullByAuthor(author);
        _context.ChangeTracker.Clear();

        //Assert
        Assert.False(await _context.Posts.AnyAsync(p => p.Author.UserName == author)); //User has no more post referencing their id
        Assert.False(await _context.Users.AnyAsync(p => p.UserName == author)); //No post under user
        //No posts changed from author to "deleted user" after full deletion
        Assert.Equal(deletedUserPosts, await _context.Posts.CountAsync(p => p.Author.UserName == "Deleted User"));
    }

}
