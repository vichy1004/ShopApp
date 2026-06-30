#pragma warning disable ASPIREINTERACTION001
using StackExchange.Redis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using System.Text.Json;

namespace Aspire.Hosting;

internal static class RedisResourceBuilderExtensions
{
    public static IResourceBuilder<RedisResource> WithFlushCacheCommand(
        this IResourceBuilder<RedisResource> builder)
    {
        builder.WithCommand(
            name: "flush-cache",
            displayName: "Flush Cache",
            executeCommand: context => OnFlushCacheAsync(builder, context),
            commandOptions: new CommandOptions
            {
                Description = "Svuota completamente la cache Redis",
                IconName = "Delete",
                IconVariant = IconVariant.Filled,
                IsHighlighted = true,
                UpdateState = ctx => ctx.ResourceSnapshot.HealthStatus is HealthStatus.Healthy
                    ? ResourceCommandState.Enabled
                    : ResourceCommandState.Disabled
            });
        return builder;
    }

    public static IResourceBuilder<RedisResource> WithCountProductsCommand(
        this IResourceBuilder<RedisResource> builder)
    {
        builder.WithCommand(
            name: "count-keys",
            displayName: "Conta Prodotti",
            executeCommand: context => OnCountProductsAsync(builder, context),
            commandOptions: new CommandOptions
            {
                Description = "Conta il numero di prodotti presenti nella cache Redis",
                IconName = "NumberSymbol",
                IconVariant = IconVariant.Filled,
                IsHighlighted = true,
                UpdateState = ctx => ctx.ResourceSnapshot.HealthStatus is HealthStatus.Healthy
                    ? ResourceCommandState.Enabled
                    : ResourceCommandState.Disabled
            });
        return builder;
    }

    private static async Task<ExecuteCommandResult> OnFlushCacheAsync(
        IResourceBuilder<RedisResource> builder,
        ExecuteCommandContext context)
    {
        var connectionString = await builder.Resource.GetConnectionStringAsync() ??
            throw new InvalidOperationException("Unable to get the Redis connection string.");

        var options = ConfigurationOptions.Parse(connectionString);
        options.AllowAdmin = true;
        await using var conn = await ConnectionMultiplexer.ConnectAsync(options);

        var interactionService = context.ServiceProvider.GetRequiredService<IInteractionService>();

        var confirmation = await interactionService.PromptConfirmationAsync(
            title: "Conferma Reset",
            message: "Sei sicuro di voler ripristinare la cache? Questa azione **non** può essere annullata.",
            options: new MessageBoxInteractionOptions
            {
                Intent = MessageIntent.Confirmation,
                PrimaryButtonText = "Resetta",
                SecondaryButtonText = "Annulla",
                ShowSecondaryButton = true,
                EnableMessageMarkdown = true
            });

        if (confirmation.Data is not true)
            return CommandResults.Failure("Il reset è stato annullato dall'utente.");

        await conn.GetServer(conn.GetEndPoints()[0]).FlushDatabaseAsync();

        await interactionService.PromptNotificationAsync(
            title: "Successo",
            message: "La cache è stata svuotata correttamente.",
            options: new NotificationInteractionOptions
            {
                Intent = MessageIntent.Success
            });

        return CommandResults.Success();
    }

    private static async Task<ExecuteCommandResult> OnCountProductsAsync(
        IResourceBuilder<RedisResource> builder,
        ExecuteCommandContext context)
    {
        var connectionString = await builder.Resource.GetConnectionStringAsync() ??
            throw new InvalidOperationException("Unable to get the Redis connection string.");

        var options = ConfigurationOptions.Parse(connectionString);
        options.AllowAdmin = true;
        await using var conn = await ConnectionMultiplexer.ConnectAsync(options);
        var db = conn.GetDatabase();

        var interactionService = context.ServiceProvider.GetRequiredService<IInteractionService>();

        var cached = await db.StringGetAsync("products:all");

        var message = cached.HasValue
            ? $"Numero prodotti: {JsonDocument.Parse(cached.ToString()).RootElement.GetArrayLength()}"
            : "Nessun prodotto presente nella cache!";

        await interactionService.PromptMessageBoxAsync(
            "Prodotti presenti in cache",
            message,
            new MessageBoxInteractionOptions
            {
                EnableMessageMarkdown = true,
                PrimaryButtonText = "Continua"
            });

        return CommandResults.Success();
    }
}
#pragma warning restore ASPIREINTERACTION001