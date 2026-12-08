using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using QuotesApi.Services;

namespace QuotesApi.Tests;

public class CollectionCancellationTests
{
    [Fact]
    public async Task CreateCollection_CancelledRequest_StopsRepositoryAdd()
    {
        var timeout = TimeSpan.FromSeconds(10);
        var repository = new BlockingCollectionRepository();

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");

        builder.Services.AddInfrastructure();
        builder.Services.AddSingleton<IClock, SystemClock>();
        builder.Services.RemoveAll<ICollectionRepository>();
        builder.Services.AddSingleton<ICollectionRepository>(repository);

        await using var app = builder.Build();
        app.MapCollectionEndpoints();
        await app.StartAsync();

        using var client = new HttpClient
        {
            BaseAddress = new Uri(app.Urls.Single())
        };
        using var requestCancellation = new CancellationTokenSource();

        var request = client.PostAsJsonAsync(
            "/collections/",
            new { Name = "My Quotes", OwnerId = 1 },
            requestCancellation.Token);

        try
        {
            await repository.AddStarted.Task.WaitAsync(timeout);
            requestCancellation.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            {
                using var response = await request.WaitAsync(timeout);
            });

            var operationCompleted = await repository.AddOutcome.Task.WaitAsync(timeout);
            Assert.False(operationCompleted);
        }
        finally
        {
            repository.ReleaseAdd.TrySetResult(true);
        }
    }

    private sealed class BlockingCollectionRepository : ICollectionRepository
    {
        public TaskCompletionSource<bool> AddStarted { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource<bool> ReleaseAdd { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource<bool> AddOutcome { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public async Task Add(Collection collection, CancellationToken cancellationToken)
        {
            AddStarted.TrySetResult(true);

            try
            {
                await ReleaseAdd.Task.WaitAsync(cancellationToken);
                AddOutcome.TrySetResult(true);
            }
            catch (OperationCanceledException)
            {
                AddOutcome.TrySetResult(false);
                throw;
            }
        }

        public Task<Collection?> GetById(int id, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task Update(Collection collection, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task Delete(Collection collection, CancellationToken cancellationToken)
            => throw new NotSupportedException();
    }
}