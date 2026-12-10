using System.Net;
using System.Net.Http.Json;
using KitapApi.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace KitapApi.Tests;

/// <summary>Hosts the API in memory with an isolated data file and a controllable clock.</summary>
public sealed class KitapApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dataFile = Path.Combine(Path.GetTempPath(), $"kitapapi-test-{Guid.NewGuid():N}.json");

    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2024, 3, 1, 10, 0, 0, TimeSpan.Zero));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Library:DataFile", _dataFile);
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (File.Exists(_dataFile)) File.Delete(_dataFile);
    }
}

public class ApiTests : IDisposable
{
    private readonly KitapApiFactory _factory = new();
    private readonly HttpClient _client;

    public ApiTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task GetBooks_ReturnsSeededCatalogue()
    {
        var books = await _client.GetFromJsonAsync<List<Kitap>>("/api/kitaplar");
        Assert.Equal(10, books!.Count);
        Assert.Contains(books, k => k.Baslik == "Tutunamayanlar");
    }

    [Fact]
    public async Task BookCrud_RoundTrip()
    {
        var create = await _client.PostAsJsonAsync("/api/kitaplar", new KitapIstek("Bereketli Topraklar Üzerinde", "Orhan Kemal", 1954, null));
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var book = await create.Content.ReadFromJsonAsync<Kitap>();
        Assert.Equal($"/api/kitaplar/{book!.Id}", create.Headers.Location!.ToString());

        var update = await _client.PutAsJsonAsync($"/api/kitaplar/{book.Id}", new KitapIstek("Bereketli Topraklar Üzerinde", "Orhan Kemal", 1954, "9789750807"));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.Equal("9789750807", (await update.Content.ReadFromJsonAsync<Kitap>())!.Isbn);

        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync($"/api/kitaplar/{book.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/kitaplar/{book.Id}")).StatusCode);
    }

    [Fact]
    public async Task CreateBook_WithInvalidData_ReturnsValidationProblem()
    {
        var response = await _client.PostAsJsonAsync("/api/kitaplar", new KitapIstek("", null, 0, null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("baslik", problem!.Errors.Keys);
        Assert.Contains("yazar", problem.Errors.Keys);
        Assert.Contains("yil", problem.Errors.Keys);
    }

    [Fact]
    public async Task CreateMember_WithInvalidEmail_ReturnsValidationProblem()
    {
        var response = await _client.PostAsJsonAsync("/api/uyeler", new UyeIstek("Ali Veli", "not-an-email"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("eposta", problem!.Errors.Keys);
    }

    [Fact]
    public async Task Borrow_SameBookTwice_ReturnsConflict()
    {
        Assert.Equal(HttpStatusCode.Created, (await Borrow(1, 1)).StatusCode);

        var second = await Borrow(1, 2);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.NotNull(await second.Content.ReadFromJsonAsync<ProblemDetails>());
    }

    [Fact]
    public async Task Borrow_MoreThanThreeBooks_ReturnsUnprocessableEntity()
    {
        for (var bookId = 1; bookId <= 3; bookId++)
            Assert.Equal(HttpStatusCode.Created, (await Borrow(bookId, 1)).StatusCode);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await Borrow(4, 1)).StatusCode);
    }

    [Fact]
    public async Task Borrow_UnknownMember_ReturnsNotFound()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await Borrow(1, 999)).StatusCode);
    }

    [Fact]
    public async Task Return_Late_ChargesFeePerDay()
    {
        var loan = await (await Borrow(2, 1)).Content.ReadFromJsonAsync<Odunc>();
        _factory.Clock.Advance(TimeSpan.FromDays(16));

        var response = await _client.PostAsync($"/api/odunc/{loan!.Id}/iade", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var returned = await response.Content.ReadFromJsonAsync<Odunc>();
        Assert.Equal(10m, returned!.GecikmeUcreti);

        var again = await _client.PostAsync($"/api/odunc/{loan.Id}/iade", null);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
    }

    [Fact]
    public async Task DeleteBook_WhileLent_ReturnsConflict()
    {
        await Borrow(3, 2);
        Assert.Equal(HttpStatusCode.Conflict, (await _client.DeleteAsync("/api/kitaplar/3")).StatusCode);
    }

    [Fact]
    public async Task Root_ServesStaticUi()
    {
        var html = await _client.GetStringAsync("/");
        Assert.Contains("KitapApi", html);
    }

    [Fact]
    public async Task MalformedJson_ReturnsBadRequestProblem()
    {
        var content = new StringContent("{bad", System.Text.Encoding.UTF8, "application/json");
        var response = await _client.PostAsync("/api/kitaplar", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
    }

    private Task<HttpResponseMessage> Borrow(int bookId, int memberId) =>
        _client.PostAsJsonAsync("/api/odunc", new OduncIstek(bookId, memberId));
}
