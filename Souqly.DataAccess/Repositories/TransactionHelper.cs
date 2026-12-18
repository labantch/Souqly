using Microsoft.EntityFrameworkCore;
using Souqly.DataAccess.Data;

namespace Souqly.DataAccess.Repositories;

internal static class TransactionHelper
{
    public static async Task ExecuteInTransactionAsync(SouqlyDbContext context, Func<Task> action)
    {
        if (!context.Database.IsRelational())
        {
            await action();
            return;
        }

        var strategy = context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await context.Database.BeginTransactionAsync();
            await action();
            await transaction.CommitAsync();
        });
    }

    public static async Task ExecuteInTransactionAsync(SouqlyDbContext context, Func<Task> action, CancellationToken cancellationToken)
    {
        if (!context.Database.IsRelational())
        {
            await action();
            return;
        }

        var strategy = context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            await action();
            await transaction.CommitAsync(cancellationToken);
        });
    }

    public static async Task<TResult> ExecuteInTransactionAsync<TResult>(SouqlyDbContext context, Func<Task<TResult>> action)
    {
        if (!context.Database.IsRelational())
            return await action();

        var strategy = context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await context.Database.BeginTransactionAsync();
            var result = await action();
            await transaction.CommitAsync();
            return result;
        });
    }

    public static async Task<TResult> ExecuteInTransactionAsync<TResult>(SouqlyDbContext context, Func<Task<TResult>> action, CancellationToken cancellationToken)
    {
        if (!context.Database.IsRelational())
            return await action();

        var strategy = context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            var result = await action();
            await transaction.CommitAsync(cancellationToken);
            return result;
        });
    }
}
