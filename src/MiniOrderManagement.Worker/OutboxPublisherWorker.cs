using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniOrderManagement.Domain.Messaging;
using MiniOrderManagement.Infrastructure;
using MiniOrderManagement.Worker.RabbitMq;
using RabbitMQ.Client;

namespace MiniOrderManagement.Worker;

public sealed class OutboxPublisherWorker(
    IServiceScopeFactory scopeFactory,
    RabbitMqConnection rabbitMq,
    TimeProvider clock,
    ILogger<OutboxPublisherWorker> logger
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PublishBatchAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Outbox publisher iteration failed");
            }
            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }

    private async Task PublishBatchAsync(CancellationToken cancellationToken)
    {
        var messages = await ClaimAsync(cancellationToken);
        if (messages.Count == 0)
            return;
        try
        {
            var connection = await rabbitMq.GetAsync(cancellationToken);
            await using var channel = await connection.CreateChannelAsync(
                new CreateChannelOptions(
                    publisherConfirmationsEnabled: true,
                    publisherConfirmationTrackingEnabled: true
                ),
                cancellationToken
            );
            await RabbitMqTopology.DeclareAsync(channel, cancellationToken);
            foreach (var message in messages)
            {
                try
                {
                    var properties = new BasicProperties
                    {
                        Persistent = true,
                        MessageId = message.EventId.ToString(),
                        Type = message.Type,
                        ContentType = "application/json",
                    };
                    await channel.BasicPublishAsync(
                        message.Exchange,
                        message.RoutingKey,
                        mandatory: true,
                        properties,
                        Encoding.UTF8.GetBytes(message.Payload),
                        cancellationToken
                    );
                    await MarkProcessedAsync(message.Id, message.LockId!.Value, cancellationToken);
                }
                catch (Exception exception)
                {
                    await MarkFailedAsync(
                        message.Id,
                        message.LockId!.Value,
                        exception,
                        cancellationToken
                    );
                    logger.LogWarning(
                        exception,
                        "Publishing outbox message {EventId} failed",
                        message.EventId
                    );
                }
            }
        }
        catch (Exception exception)
        {
            foreach (var message in messages)
                await MarkFailedAsync(
                    message.Id,
                    message.LockId!.Value,
                    exception,
                    cancellationToken
                );
            throw;
        }
    }

    private async Task<List<OutboxMessage>> ClaimAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var now = clock.GetUtcNow();
        var messages = await db
            .OutboxMessages.FromSqlInterpolated(
                $@"
            SELECT * FROM ""OutboxMessages""
            WHERE ""ProcessedAt"" IS NULL AND ""NextRetryAt"" <= {now}
              AND (""LockedUntil"" IS NULL OR ""LockedUntil"" < {now})
            ORDER BY ""OccurredAt"" FOR UPDATE SKIP LOCKED LIMIT 20"
            )
            .ToListAsync(cancellationToken);
        var lockId = Guid.NewGuid();
        foreach (var message in messages)
            message.Claim(lockId, now.AddMinutes(1));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return messages;
    }

    private async Task MarkProcessedAsync(Guid id, Guid lockId, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var message = await db.OutboxMessages.SingleAsync(
            x => x.Id == id && x.LockId == lockId,
            cancellationToken
        );
        message.MarkProcessed(clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task MarkFailedAsync(
        Guid id,
        Guid lockId,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var message = await db.OutboxMessages.SingleOrDefaultAsync(
            x => x.Id == id && x.LockId == lockId,
            cancellationToken
        );
        if (message is null)
            return;
        var delay = TimeSpan.FromSeconds(Math.Min(300, Math.Pow(2, message.RetryCount + 1)));
        message.MarkFailed(exception.Message, clock.GetUtcNow().Add(delay));
        await db.SaveChangesAsync(cancellationToken);
    }
}
