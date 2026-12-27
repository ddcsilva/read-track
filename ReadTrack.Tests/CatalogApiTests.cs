using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ReadTrack.Repository;
using ReadTrack.Shared.DataTransferObjects;
using Xunit;

namespace ReadTrack.Tests;

public sealed class CatalogApiTests : IDisposable
{
    private const string Orwell = "c9d4c053-49b6-410c-bc78-2d54a9991870";
    private const string Tolkien = "3d490a70-94ce-4d15-9494-5248280c2ce3";
    private readonly SqliteConnection _database = new("Data Source=:memory:");
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public CatalogApiTests()
    {
        _database.Open();
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureServices(services =>
            {
                // Never run the tests against a developer's configured SQL Server.
                services.RemoveAll<IDbContextOptionsConfiguration<RepositoryContext>>();
                services.AddDbContext<RepositoryContext>(options => options.UseSqlite(_database));
            });
        });
        _client = _factory.CreateClient();
    }

    [Theory]
    [InlineData("/", "text/html")]
    [InlineData("/style.css", "text/css")]
    [InlineData("/app.js", "text/javascript")]
    [InlineData("/api.js", "text/javascript")]
    [InlineData("/art/library.svg", "image/svg+xml")]
    public async Task Library_StaticAssets_AreServedByApi(string path, string mediaType)
    {
        var response = await _client.GetAsync(path, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(mediaType, response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task ListAuthors_SeedData_ReturnsOrderedAuthorsAndSupportsPagination()
    {
        var authors = await _client.GetFromJsonAsync<AuthorDto[]>("/api/authors", TestContext.Current.CancellationToken);
        Assert.NotNull(authors);
        Assert.Equal(["George Orwell", "J. R. R. Tolkien"], authors.Select(a => a.Name));

        var page = await _client.GetFromJsonAsync<AuthorDto[]>("/api/authors?page=2&pageSize=1", TestContext.Current.CancellationToken);
        Assert.Equal(authors[1], Assert.Single(page!));
    }

    [Fact]
    public async Task ListBooks_AuthorFilter_AppliesBeforePagination()
    {
        var books = await _client.GetFromJsonAsync<BookDto[]>($"/api/books?authorId={Tolkien}&pageSize=1", TestContext.Current.CancellationToken);
        Assert.Equal("O Senhor dos Anéis", Assert.Single(books!).Title);
    }

    [Fact]
    public async Task Author_ValidInput_CanBeCreatedUpdatedAndDeleted()
    {
        var created = await _client.PostAsJsonAsync("/api/authors",
            new { name = "  Machado de Assis ", mainGenre = "Romance" }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var uri = created.Headers.Location;
        Assert.NotNull(uri);
        var author = await _client.GetFromJsonAsync<AuthorDto>(uri, TestContext.Current.CancellationToken);
        Assert.Equal("Machado de Assis", author!.Name);
        Assert.Equal($"/api/authors/{author.Id}", uri.AbsolutePath);

        var update = await _client.PutAsJsonAsync(uri, new { name = author.Name, mainGenre = "Conto" }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        Assert.Equal("Conto", (await _client.GetFromJsonAsync<AuthorDto>(uri, TestContext.Current.CancellationToken))!.MainGenre);

        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync(uri, TestContext.Current.CancellationToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(uri, TestContext.Current.CancellationToken)).StatusCode);
    }

    [Fact]
    public async Task Book_ValidInput_CanBeCreatedReassignedAndDeleted()
    {
        var created = await _client.PostAsJsonAsync("/api/books",
            new { title = "Teste", genre = "Romance", pageCount = 100, authorId = Orwell }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var uri = created.Headers.Location;
        Assert.NotNull(uri);
        var book = await _client.GetFromJsonAsync<BookDto>(uri, TestContext.Current.CancellationToken);
        Assert.Equal(Guid.Parse(Orwell), book!.AuthorId);

        var update = await _client.PutAsJsonAsync(uri,
            new { title = "Novo título", genre = "Fantasia", pageCount = 101, authorId = Tolkien }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        var updated = await _client.GetFromJsonAsync<BookDto>(uri, TestContext.Current.CancellationToken);
        Assert.Equal(new BookDto(book.Id, "Novo título", 101, "Fantasia", Guid.Parse(Tolkien)), updated);

        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync(uri, TestContext.Current.CancellationToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(uri, TestContext.Current.CancellationToken)).StatusCode);
    }

    [Fact]
    public async Task DeleteAuthor_WithBooks_ReturnsConflictAndPreservesCatalog()
    {
        var response = await _client.DeleteAsync($"/api/authors/{Orwell}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var books = await _client.GetFromJsonAsync<BookDto[]>($"/api/books?authorId={Orwell}", TestContext.Current.CancellationToken);
        Assert.Equal(2, books!.Length);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/authors/{Orwell}", TestContext.Current.CancellationToken)).StatusCode);
    }

    [Theory]
    [InlineData("/api/books?page=0")]
    [InlineData("/api/authors?page=2147483647")]
    [InlineData("/api/authors?pageSize=101")]
    [InlineData("/api/books?authorId=abc")]
    public async Task List_InvalidParameters_ReturnsValidationProblem(string url)
    {
        var response = await _client.GetAsync(url, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("   ", 10)]
    [InlineData("Um livro", 0)]
    [InlineData("Um livro", -1)]
    [InlineData("Um título maior que trinta caracteres", 10)]
    public async Task CreateBook_InvalidData_ReturnsBadRequest(string title, int pageCount)
    {
        var response = await _client.PostAsJsonAsync("/api/books",
            new { title, genre = "Teste", pageCount, authorId = Orwell }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateAuthor_BlankName_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/authors", new { name = "  ", mainGenre = "Conto" }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateBook_UnknownAuthor_ReturnsNotFound()
    {
        var response = await _client.PostAsJsonAsync("/api/books",
            new { title = "Teste", genre = "Romance", pageCount = 100, authorId = Guid.NewGuid() }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetOpenApi_Development_DescribesBothResources()
    {
        var spec = await _client.GetFromJsonAsync<JsonElement>("/openapi/v1.json", TestContext.Current.CancellationToken);
        var paths = spec.GetProperty("paths");
        foreach (var resource in new[] { "authors", "books" })
        {
            var list = paths.GetProperty($"/api/{resource}");
            var item = paths.GetProperty($"/api/{resource}/{{id}}");
            Assert.True(list.TryGetProperty("get", out _));
            Assert.True(list.TryGetProperty("post", out _));
            Assert.True(item.TryGetProperty("get", out _));
            Assert.True(item.TryGetProperty("put", out _));
            Assert.True(item.TryGetProperty("delete", out _));
        }
    }

    [Fact]
    public async Task ListAuthors_DatabaseFailure_HidesInternalDetails()
    {
        using var command = _database.CreateCommand();
        command.CommandText = "DROP TABLE Books; DROP TABLE Authors";
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);

        var response = await _client.GetAsync("/api/authors", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains("Erro interno no servidor", body);
        Assert.DoesNotContain("Sqlite", body);
        Assert.DoesNotContain("stackTrace", body);
    }

    [Theory]
    [InlineData("/scalar/")]
    [InlineData("/openapi/v1.json")]
    [InlineData("/api/authors/test-exception")]
    public async Task Get_Production_DoesNotExposeDevelopmentRoutes(string path)
    {
        using var production = _factory.WithWebHostBuilder(builder => builder.UseEnvironment("Production"));
        using var client = production.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        client.DefaultRequestHeaders.Add("Origin", "https://example.org");
        var response = await client.GetAsync(path, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.Contains("nosniff", response.Headers.GetValues("X-Content-Type-Options"));
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        _database.Dispose();
    }
}
