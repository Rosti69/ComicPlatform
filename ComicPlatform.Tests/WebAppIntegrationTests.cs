using System.Net;
using ComicPlatform.Data;
using ComicPlatform.Data.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace ComicPlatform.Tests;

public class WebAppIntegrationTests : IClassFixture<TestApplicationFactory>
{
    private readonly TestApplicationFactory _factory;

    public WebAppIntegrationTests(TestApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CatalogEncodesTitlesAndTreatsSearchAsData()
    {
        await SeedComicsAsync();
        var client = _factory.CreateClient();

        var catalog = await client.GetStringAsync("/Comics");
        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", catalog);
        Assert.DoesNotContain("<script>alert(1)</script>", catalog);

        var search = await client.GetAsync("/Comics?search=%27%20OR%201%3D1%20--");
        Assert.Equal(HttpStatusCode.OK, search.StatusCode);
    }

    [Fact]
    public async Task CatalogPaginatesResults()
    {
        await SeedComicsAsync();
        var client = _factory.CreateClient();

        var firstPage = await client.GetStringAsync("/Comics?page=1");
        var secondPage = await client.GetStringAsync("/Comics?page=2");

        Assert.Contains("page=2", firstPage);
        Assert.Contains("Extra comic 14", secondPage);
    }

    [Fact]
    public async Task GenreDetailsShowsComicsAndNavigationButtons()
    {
        await SeedComicsAsync();
        int genreId;
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var genre = new Genre { Name = "Integration Genre", Slug = "integration-genre" };
            db.Genres.Add(genre);
            await db.SaveChangesAsync();

            var comic = await db.Comics.FirstAsync(c => c.Title == "<script>alert(1)</script>");
            db.ComicGenres.Add(new ComicGenre { ComicId = comic.Id, GenreId = genre.Id });
            await db.SaveChangesAsync();
            genreId = genre.Id;
        }

        var client = _factory.CreateClient();
        var indexResponse = await client.GetAsync("/Genres");
        var indexContent = await indexResponse.Content.ReadAsStringAsync();
        var response = await client.GetAsync($"/Genres/Details/{genreId}");
        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, indexResponse.StatusCode);
        Assert.Contains("Разгледай", indexContent);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Всички жанрове", content);
        Assert.Contains("Всички комикси", content);
        Assert.Contains("Отвори комикса", content);
        Assert.Contains("Integration Author", content);
    }

    [Fact]
    public async Task AdminAreaRequiresAdministratorAuthentication()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync("/Admin");

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Contains("/Identity/Account/Login", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task HomePageActionLinksNavigateToTheirDestinations()
    {
        var client = _factory.CreateClient();

        var content = await client.GetStringAsync("/");

        Assert.Contains("href=\"/Comics\"", content);
        Assert.Contains("href=\"/Genres\"", content);
        Assert.Contains("href=\"/Identity/Account/Register\"", content);
    }

    private async Task SeedComicsAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        if (await db.Comics.AnyAsync())
            return;

        var author = new AppUser
        {
            Id = "integration-author",
            UserName = "integration-author",
            NormalizedUserName = "INTEGRATION-AUTHOR",
            Email = "author@example.test",
            NormalizedEmail = "AUTHOR@EXAMPLE.TEST",
            DisplayName = "Integration Author"
        };
        db.Users.Add(author);
        db.Comics.Add(new Comic
        {
            Title = "<script>alert(1)</script>",
            Description = "Security test",
            AuthorId = author.Id,
            Status = ComicStatus.Published,
            CreatedAt = DateTime.UtcNow
        });
        for (var index = 1; index <= 14; index++)
        {
            db.Comics.Add(new Comic
            {
                Title = $"Extra comic {index}",
                Description = "Pagination test",
                AuthorId = author.Id,
                Status = ComicStatus.Published,
                CreatedAt = DateTime.UtcNow.AddMinutes(-index)
            });
        }

        await db.SaveChangesAsync();
    }
}

public sealed class TestApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<ApplicationDbContext>();
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase("ComicPlatform.IntegrationTests"));
        });
    }
}
