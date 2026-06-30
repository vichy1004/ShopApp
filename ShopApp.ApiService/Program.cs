using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OpenAI;
using OpenAI.Chat;
using OpenTelemetry.Metrics;
using StackExchange.Redis;
using Elsa.Extensions;
using MassTransit;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddCors(options =>
{
    options.AddPolicy(
        "AllowAllOrigins",
        builder =>
        {
            builder.WithOrigins("http://localhost:4200")
            .AllowAnyMethod().AllowAnyHeader();
        }
    );
});

builder.Services.AddProblemDetails();

if(builder.Configuration.GetConnectionString("seq") is not null)
    builder.AddSeqEndpoint(connectionName: "seq");

builder.AddRedisClient(connectionName: "redis");

/*builder.AddRabbitMQClient(connectionName: "rabbitmq");
builder.Services.AddHostedService<ReviewConsumer>();*/
builder.Services.AddMassTransit(mt =>
{
    //mt.AddConsumer<ReviewConsumer>();

    mt.UsingRabbitMq((ctx, cfg) =>
    {
        // Aspire inietta la connection string tramite questa chiave
        var connectionString = builder.Configuration
            .GetConnectionString("rabbitmq")!;
        
        cfg.Host(new Uri(connectionString));
        
        /*
        cfg.ReceiveEndpoint("elsa-review-added-event", e =>
        {
            e.Bind("reviews", b =>
            {
                b.ExchangeType = "fanout";
                b.Durable = true;
            });
            e.ConfigureConsumer<ReviewConsumer>(ctx);
        });*/
    });
});

builder.AddSqlServerDbContext<ShopAppContext>(connectionName: "ShopAppDb");

builder.Services.AddElsa(elsa =>
{
    elsa.UseHttp(http => http.ConfigureHttpOptions = options =>
    {
        var baseUrl = Environment.GetEnvironmentVariable("ELSA_BASE_URL");

        if (string.IsNullOrWhiteSpace(baseUrl))
            throw new InvalidOperationException("ELSA_BASE_URL not set");

        options.BaseUrl = new Uri(baseUrl);
        options.BasePath = "/workflows";
    });
});


builder.AddMongoDBClient(connectionName: "reviewsdb");

builder.AddOpenAIClient("chat");
builder.Services.AddScoped<ChatService>();
builder.Services.AddScoped<ProductAiService>();
builder.Services.AddScoped<IReviewRepository, ReviewRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.Decorate<IProductRepository, CachedProductRepository>();

builder.Services.AddAuthentication()
                .AddKeycloakJwtBearer(
                    serviceName: "keycloak",
                    realm: "api",
                    options =>
                    {
                        options.Audience = "store.api";

                        // For development only - disable HTTPS metadata validation
                        // In production, use explicit Authority configuration instead
                        /*if (builder.Environment.IsDevelopment())
                        {*/
                            options.RequireHttpsMetadata = false;
                        //}
                    });

builder.Services.AddOpenTelemetry()
       .WithMetrics(metrics =>
       {
           metrics.AddAspNetCoreInstrumentation();
           metrics.AddPrometheusExporter();
       });

builder.Services.AddOpenApi();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ShopAppContext>();

    var retries = 5;
    while (retries > 0)
    {
        try
        {
            db.Database.Migrate();
            break;
        }
        catch (Exception)
        {
            retries--;
            if (retries == 0) throw;
            Thread.Sleep(3000); // aspetta 3 secondi e riprova
        }
    }
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Endpoint di test
app.MapGet("/", () => "API service is running.");

app.MapPrometheusScrapingEndpoint();
app.MapDefaultEndpoints(); // Aspire health checks
app.UseHttpsRedirection();
app.MapControllers();
app.UseCors("AllowAllOrigins");

app.MapPost("api/ai/chat", async ([FromServices] ProductAiService ai, [FromBody] AiRequest req) =>
{
    var response = await ai.AskAsync(req.prompt);
    return Results.Ok(new { response });
});

app.Run();
