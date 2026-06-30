var builder = DistributedApplication.CreateBuilder(args);

#region HELPER
var config = builder.Configuration;
// poi l'helper locale che usa config tramite closure
void InjectEnv<T>(IResourceBuilder<T> resource, string sectionPath)
    where T : IResourceWithEnvironment
{
    resource.WithEnvironment(ctx => {
        var section = config.GetSection(sectionPath);
        foreach (var entry in section.GetChildren())
            if (entry.Value is not null)
                ctx.EnvironmentVariables[entry.Key] = entry.Value;
    });
}
#endregion

var registryEndpoint = builder.AddParameter("registry-endpoint");
var registryRepository = builder.AddParameter("registry-repository");
var deploymentMode = builder.Configuration["Deployment:Mode"] ?? "Docker";

if (!builder.ExecutionContext.IsRunMode)
{
    if(deploymentMode is "Docker")
        builder.AddDockerComposeEnvironment("compose");
    else if(deploymentMode is "Kubernetes")
        builder.AddKubernetesEnvironment("k8s");
}
    
#region CHAT IA
var chat = builder.AddGitHubModel("chat", "openai/gpt-4o-mini")
                  .WithIconName("Bot", IconVariant.Filled);
#endregion

#region CACHE             
var redis = builder.AddRedis("redis")
                   .WithLifetime(ContainerLifetime.Persistent)
                   .WithDataVolume()
                   .WithPersistence(
                       interval: TimeSpan.FromMinutes(5),
                       keysChangedThreshold: 100)
                   .WithUrls(ctx => ctx.Urls.ForEach(url =>
                        url.DisplayLocation = UrlDisplayLocation.DetailsOnly))
                   .WithIconName("Flash", IconVariant.Filled)
                   .WithFlushCacheCommand()//pulisce la cache
                   .WithCountProductsCommand(); //conta i prodotti
#endregion

#region KEYCLOAK
var keycloak = builder.AddKeycloak("keycloak", 8081)
    .WithDataVolume()
    .WithExternalHttpEndpoints()
    .WithIconName("KeyMultiple", IconVariant.Filled)
    .WithUrlForEndpoint("https", url =>{
        url.DisplayText = "Keycloak";
        url.DisplayLocation = UrlDisplayLocation.SummaryAndDetails;
    })
    .WithUrlForEndpoint("http", url =>{
        url.DisplayLocation = UrlDisplayLocation.DetailsOnly;
    });

InjectEnv(keycloak, "Services:Keycloak:Env");
#endregion

#region DB

//var sqlPassword = builder.AddParameter("sql-password", secret: true);
var sql = builder.AddSqlServer("sql")
                  // permette di persistere il container nel tempo, velocizzando i tempi di avvio
                 .WithLifetime(ContainerLifetime.Persistent)
                 .WithDataVolume() //permette con il comando aspire run che il database venga persistito qualcosa venisse lanciato docker stop     
                 .WithUrls(ctx => ctx.Urls.ForEach(url =>
                        url.DisplayLocation = UrlDisplayLocation.DetailsOnly))
                 .WithIconName("DatabaseMultiple", IconVariant.Filled);
        
var db = sql.AddDatabase("ShopAppDb");

var mongodb = builder.AddMongoDB("mongodb")
                     .WithLifetime(ContainerLifetime.Persistent)
                     .WithDataVolume()
                     .WithUrls(ctx => ctx.Urls.ForEach(url =>
                        url.DisplayLocation = UrlDisplayLocation.DetailsOnly))
                     .WithIconName("LeafOne", IconVariant.Filled);
                     
var db2 = mongodb.AddDatabase("reviewsdb");

#endregion

#region RABBITMQ
var rabbitUser = builder.AddParameter("rabbit-user");
var rabbitPass = builder.AddParameter("rabbit-password", secret: true);
var rabbit = builder.AddRabbitMQ("rabbitmq", rabbitUser, rabbitPass)
                    .WithLifetime(ContainerLifetime.Persistent)
                    .WithManagementPlugin()
                    .WithIconName("FoodCarrot", IconVariant.Filled)
                    .WithUrlForEndpoint("http", url =>{
                        url.DisplayText = "RabbitMQ";
                        url.DisplayLocation = UrlDisplayLocation.SummaryAndDetails;
                    })
                    .WithUrlForEndpoint("tcp", url =>{
                        url.DisplayLocation = UrlDisplayLocation.DetailsOnly;
                    });
#endregion

#region Elsa
var elsa = builder
    .AddContainer("elsa", "elsaworkflows/elsa-server")
    .WithHttpEndpoint(port: 5001, targetPort: 5001)
    .WithHttpHealthCheck("/health")
    .WithExternalHttpEndpoints()
    .WithReference(rabbit)
    .WithExplicitStart()
    .WaitFor(rabbit)
    .WaitFor(sql)
    .WithUrlForEndpoint("http", url => {
        url.DisplayText = "Elsa";
        url.DisplayLocation = UrlDisplayLocation.SummaryAndDetails;
    })
    .WithIconName("Flow", IconVariant.Filled);

/*var elsaDb = sql.AddDatabase("ElsaDb"); // database dedicato per Elsa
var elsa = builder.AddProject<Projects.ElsaServer>("elsa")
                  .WithHttpEndpoint(port: 16000, targetPort: 5001)
                  .WithExternalHttpEndpoints()
                  .WithReference(elsaDb)
                  .WithReference(rabbit)
                  .WaitFor(elsaDb)
                  .WaitFor(rabbit)
                  .WithUrlForEndpoint("http", url =>{
                    url.DisplayText = "Elsa";
                    url.DisplayLocation = UrlDisplayLocation.SummaryAndDetails;
                   })
                  .WithIconName("Flow", IconVariant.Filled);*/
InjectEnv(elsa, "Services:Elsa:Env");
#endregion

#region API
var api = builder.AddProject<Projects.ShopApp_ApiService>("shopapi")
                 .WithHttpEndpoint(port: 5100, name: "metrics")
                 .WithReference(db)
                 .WithReference(db2)
                 .WithReference(redis)
                 .WithReference(chat)
                 .WithReference(rabbit)
                 .WithReference(keycloak)
                 .WaitFor(db)
                 .WaitFor(db2)
                 .WaitFor(redis)
                 .WaitFor(rabbit)
                 //.WaitFor(keycloak)
                 .WithUrls(ctx => ctx.Urls.ForEach(url =>
                    url.DisplayLocation = UrlDisplayLocation.DetailsOnly));

InjectEnv(api, "Services:Elsa:Env");

if (builder.ExecutionContext.IsRunMode)
{
    var seq = builder.AddSeq("seq")
                     .WithDataVolume()
                     .WithLifetime(ContainerLifetime.Persistent)
                     .WithEnvironment("ACCEPT_EULA", "Y")
                     .WithUrlForEndpoint("http", url =>{
                        url.DisplayText = "Seq";
                        url.DisplayLocation = UrlDisplayLocation.SummaryAndDetails;
                     })
                     .WithIconName("DataTrending", IconVariant.Filled);
    api.WithReference(seq).WaitFor(seq);
}
#endregion

#region PROMETHEUS + GRAFANA
var prometheusConfig = builder.ExecutionContext.IsRunMode
    ? "prometheus.run.yml"
    : "prometheus.deploy.yml";

var prometheus = builder.AddContainer("prometheus", "prom/prometheus")
                        .WithHttpEndpoint(port: 9090, targetPort: 9090)
                        .WithExternalHttpEndpoints()
                        .WithExplicitStart()
                        .WithLifetime(ContainerLifetime.Persistent)
                        //.WithBindMount(prometheusConfig, "/etc/prometheus/prometheus.yml")
                        .WithIconName("WeatherBlowingSnow", IconVariant.Filled)
                        .WithUrls(ctx => ctx.Urls.ForEach(url =>
                            url.DisplayLocation = UrlDisplayLocation.DetailsOnly));

var grafana = builder.AddContainer("grafana", "grafana/grafana")
                     .WithHttpEndpoint(port: 3000, targetPort: 3000)
                     .WithExternalHttpEndpoints()
                     .WithExplicitStart()
                     .WithVolume("grafana-data", "/var/lib/grafana")
                     .WithLifetime(ContainerLifetime.Persistent)
                     //.WaitFor(prometheus)
                     .WithUrlForEndpoint("http", url =>{
                        url.DisplayText = "Grafana";
                        url.DisplayLocation = UrlDisplayLocation.SummaryAndDetails;
                     })
                    .WithIconName("Board", IconVariant.Filled);;
InjectEnv(grafana, "Services:Grafana:Env");

#endregion

#region ANGULAR
/*
IResourceBuilder<IResource> angular;

if (builder.ExecutionContext.IsRunMode) //aspire run
{
   angular = builder.AddNpmApp("angular", "../ShopApp.Web", "start")
                    .WithHttpEndpoint(port: 4200, isProxied: false)
                    .WithHttpHealthCheck("/health")
                    .WithExternalHttpEndpoints()
                    .WithReference(api)
                    .WaitFor(api)
                    .WithUrlForEndpoint("http", url =>{
                        url.DisplayText = "ShopApp";
                        url.DisplayLocation = UrlDisplayLocation.SummaryAndDetails;
                    })
                    .WithIconName("Globe", IconVariant.Filled);
}
else //aspire deploy
{*/
   /*var angular = builder.AddDockerfile("angular", "../ShopApp.Web")
                    .WithBuildArg("ANGULAR_CONFIGURATION", builder.ExecutionContext.IsRunMode
                        ? "development"
                        : "production")
                    .WithEnvironment("API_BASE_URL", builder.ExecutionContext.IsRunMode
                        ? "https://localhost:7345"
                        : "http://shopapi:8080")
                    .WithHttpEndpoint(port: 4200, targetPort: 80)
                    .WithHttpHealthCheck("/health")
                    .WithExternalHttpEndpoints()
                    .WithReference(api)
                    .WaitFor(api)
                    .WithUrlForEndpoint("http", url =>{
                        url.DisplayText = "ShopApp";
                        url.DisplayLocation = UrlDisplayLocation.SummaryAndDetails;
                    })
                    .WithIconName("Globe", IconVariant.Filled);*/
    var angular = builder.AddDockerfile("angular", "../ShopApp.Web")
                    .WithBuildArg("ANGULAR_CONFIGURATION", builder.ExecutionContext.IsRunMode
                        ? "development"
                        : "production")
                    .WithEnvironment("API_BASE_URL", builder.ExecutionContext.IsRunMode
                        ? "https://localhost:7345"
                        : "http://shopapi:8080")
                    .WithHttpEndpoint(port: 4200, targetPort: 80)
                    .WithHttpHealthCheck("/health")
                    .WithExternalHttpEndpoints()
                    .WithExplicitStart()
                    .WithReference(api)
                    .WaitFor(api)
                    .WithUrlForEndpoint("http", url =>{
                        url.DisplayText = "ShopApp";
                        url.DisplayLocation = UrlDisplayLocation.SummaryAndDetails;
                    })
                    .WithIconName("Globe", IconVariant.Filled);
//}
#endregion

builder.Build().Run();
