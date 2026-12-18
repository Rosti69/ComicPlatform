using ComicPlatform.Data;
using ComicPlatform.Data.Entities;
using ComicPlatform.Core.Dtos;
using ComicPlatform.Core.Services;
using ComicPlatform.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ComicPlatform.Tests;

public class ComicWorkflowServiceTests
{
    [Fact]
    public async Task PublishFailsWhenComicHasNoPages()
    {
        await using var context = CreateContext();
        context.Comics.Add(CreateComic(10));
        await context.SaveChangesAsync();

        var service = new ComicWorkflowService(context);

        var result = await service.PublishAsync(10);
        Assert.False(result.Succeeded);
        Assert.Equal(ComicPublishFailureReason.NoPages, result.FailureReason);
        Assert.Equal(ComicStatus.Draft, (await context.Comics.FindAsync(10))!.Status);
    }

    [Fact]
    public async Task PublishSetsStatusAndTimestampWhenPagesExist()
    {
        await using var context = CreateContext();
        var comic = CreateComic(11);
        comic.Chapters.Add(new Chapter
        {
            Title = "First",
            ChapterNumber = 1,
            Pages = [new ComicPage { PageNumber = 1, ImageUrl = "https://example.test/page.jpg" }]
        });
        context.Comics.Add(comic);
        await context.SaveChangesAsync();

        var service = new ComicWorkflowService(context);

        var result = await service.PublishAsync(11);
        Assert.True(result.Succeeded);
        Assert.Null(result.FailureReason);
        var publishedComic = await context.Comics.FindAsync(11);
        Assert.Equal(ComicStatus.Published, publishedComic!.Status);
        Assert.NotNull(publishedComic.PublishedAt);
    }

    [Fact]
    public async Task PublishReturnsFalseForMissingComic()
    {
        await using var context = CreateContext();
        var service = new ComicWorkflowService(context);

        var result = await service.PublishAsync(999);
        Assert.False(result.Succeeded);
        Assert.Equal(ComicPublishFailureReason.ComicNotFound, result.FailureReason);
    }

    [Fact]
    public async Task DemoAccountSeederCreatesAccountAndAssignsConfiguredRole()
    {
        using var services = CreateIdentityServices();
        await using (var scope = services.CreateAsyncScope())
        {
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            Assert.True((await roles.CreateAsync(new IdentityRole("Reader"))).Succeeded);
        }

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DemoAccounts:Reader:Email"] = "reader@example.test",
                ["DemoAccounts:Reader:Password"] = "Strong!Password123"
            })
            .Build();

        await DemoAccountSeeder.SeedAsync(services, configuration);

        await using var verifyScope = services.CreateAsyncScope();
        var users = verifyScope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = await users.FindByEmailAsync("reader@example.test");
        Assert.NotNull(user);
        Assert.True(await users.IsInRoleAsync(user, "Reader"));
    }

    [Fact]
    public async Task DemoAccountSeederRejectsIncompleteConfiguration()
    {
        using var services = CreateIdentityServices();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DemoAccounts:Reader:Email"] = "reader@example.test"
            })
            .Build();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => DemoAccountSeeder.SeedAsync(services, configuration));
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private static ServiceProvider CreateIdentityServices()
    {
        var services = new ServiceCollection();
        var databaseName = Guid.NewGuid().ToString();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase(databaseName));
        services.AddIdentityCore<AppUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();
        return services.BuildServiceProvider();
    }

    private static Comic CreateComic(int id) => new()
    {
        Id = id,
        Title = $"Comic {id}",
        AuthorId = "author",
        Description = "Test comic"
    };
}
