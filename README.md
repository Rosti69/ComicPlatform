# ComicPlatform

ComicPlatform is an ASP.NET Core MVC application for discovering, publishing, and reading comics. It uses ASP.NET Core Identity, Entity Framework Core, and SQL Server.

## Features

- **Reader:** browse and filter published comics, read chapter pages, review comics, save favorites and reading progress, and receive update notifications.
- **Author:** manage personal comic drafts, add chapters and pages, and publish comics after adding page content.
- **Administrator:** moderate comments and reports, manage users and genres/tags, and view platform statistics.
- **All users:** maintain a profile. New accounts are Readers; signed-in users can activate the Author role.

Draft comics are private to their author and administrators. Comic images must use HTTP or HTTPS URLs.

## Architecture

- `ComicPlatform.Data` contains the Identity user, domain entities, EF Core context, SQL Server migrations, seeded genres, and role seeding.
- `ComicPlatform.Web` contains MVC controllers and Razor views, view models, Identity pages, and injected workflow services.
- `ComicPlatform.Tests` contains unit tests for business rules/services and web integration tests.

The application uses MVC for its presentation flow and a small service layer for comic workflow rules. EF Core's `ApplicationDbContext` is injected into data-using controllers and services; no separate repository layer is needed for this project.

## Run locally

Requirements: .NET 10 SDK and a SQL Server instance. A Docker container can be used without Docker Compose:

```powershell
docker run --name comicplatform-sqlserver -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD="<your-strong-password>" -p 1433:1433 -d mcr.microsoft.com/mssql/server:2022-latest
```

Keep the connection string and passwords out of source control. Configure the local connection with .NET User Secrets:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=ComicPlatform;User Id=sa;Password=<your-strong-password>;TrustServerCertificate=True" --project .\ComicPlatform.Web
dotnet run --project .\ComicPlatform.Web
```

The project applies pending EF Core migrations and creates the `Reader`, `Author`, and `Administrator` roles when started in Development. Stop the SQL Server container when finished with `docker stop comicplatform-sqlserver`.

### Administrator and demo accounts

Register a normal account first. To promote that account, set its email as protected local configuration and restart the app:

```powershell
dotnet user-secrets set "Admin:Email" "admin@example.com" --project .\ComicPlatform.Web
```

For optional demo accounts, configure both `DemoAccounts:<Role>:Email` and `DemoAccounts:<Role>:Password` for `Reader`, `Author`, or `Administrator` using User Secrets. The app creates configured demo accounts at startup; no default passwords are stored in the repository.

## Database changes

Create a migration after changing the data model:

```powershell
dotnet ef migrations add <MigrationName> --project .\ComicPlatform.Data --startup-project .\ComicPlatform.Web
```

In Development, startup applies pending migrations automatically. Other environments should apply migrations through the deployment process.

## Tests and CI

Run all unit and integration tests and enforce at least 65% line coverage for the application service layer:

```powershell
dotnet test .\ComicPlatform.Tests\ComicPlatform.Tests.csproj /p:CollectCoverage=true /p:CoverletOutputFormat=cobertura "/p:Include=[ComicPlatform.Web]ComicPlatform.Web.Services.*" /p:Threshold=65 /p:ThresholdType=line
```

GitHub Actions runs the same test and coverage gate on pushes and pull requests.

## Comparable platforms

| Platform | Observed strengths | Trade-off for this project |
| --- | --- | --- |
| [WEBTOON](https://www.webtoons.com/en/creators101/webtoon-canvas) | CANVAS provides creator resources and publishing pathways; its [ranking pages](https://www.webtoons.com/en/ranking/trending) support trending and genre discovery. | Its creator-growth and ranking breadth is beyond this small project; ComicPlatform focuses on a simple catalog and author-owned publishing workflow. |
| [Tapas](https://tapas.io/) | Supports both comics and novels, with genre-based discovery (see its [novel catalog](https://tapas.io/novels)). | Supporting multiple formats expands the content model; ComicPlatform intentionally concentrates on comics, chapters, and pages. |
| [MANGA Plus by SHUEISHA](https://mangaplus.shueisha.co.jp/) | Provides a publisher-branded digital manga catalog. | Its publisher-focused catalog is a different model from ComicPlatform's self-service Author role and user-submitted comics. |

These comparisons use the platforms' official public pages and are scoped to visible product features, not a feature-by-feature technical audit.

## Implementation milestones

1. Establish MVC, Identity, SQL Server persistence, migrations, and the Reader/Author/Administrator roles.
2. Add comic drafts, chapter/page publishing, catalog discovery, and the reading experience.
3. Add profiles, reviews, favorites, progress, and notifications.
4. Add administration and reporting workflows, automated tests, coverage enforcement, and CI.
