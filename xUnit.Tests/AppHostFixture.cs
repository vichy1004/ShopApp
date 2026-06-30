using Aspire.Hosting;

namespace xUnit.Tests.Tests;

public class AppHostFixture : IAsyncLifetime
{
    public DistributedApplication App { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var builder = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.ShopApp_AppHost>();

        builder.Services.ConfigureHttpClientDefaults(c =>
            c.AddStandardResilienceHandler());

        App = await builder.BuildAsync();
        await App.StartAsync();

        await App.ResourceNotifications
            .WaitForResourceHealthyAsync("shopapi")
            .WaitAsync(TimeSpan.FromMinutes(10));
    }

    public async Task DisposeAsync() => await App.DisposeAsync();
}

[CollectionDefinition("AppHost")]
public class AppHostCollection : ICollectionFixture<AppHostFixture> { }

[Collection("AppHost")]
public class ShopApiTests(AppHostFixture fixture)
{
    [Fact]
    public async Task GetHealthReturnsOk()
    {
        var client = fixture.App.CreateHttpClient("shopapi");
        var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetProductsReturnsOk()
    {
        var client = fixture.App.CreateHttpClient("shopapi");
        var response = await client.GetAsync("/api/products");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}