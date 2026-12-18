using EventHub.Api.BackgroundJobs;
using EventHub.Application.BackgroundJobs;
using Microsoft.Extensions.Logging.Abstractions;

namespace EventHub.Tests.Unit;

public sealed class BackgroundJobsTests
{
    [Fact]
    public async Task Queue_ReturnsSameWorkItem()
    {
        var queue = new BackgroundTaskQueue();
        Func<CancellationToken, Task> workItem = _ => Task.CompletedTask;

        await queue.QueueAsync(workItem);
        var dequeued = await queue.DequeueAsync(CancellationToken.None);

        Assert.Same(workItem, dequeued);
    }

    [Fact]
    public void StatusStore_TracksKnownJobsOnly()
    {
        var store = new InMemoryJobStatusStore();
        var jobId = store.CreateJob();

        Assert.Equal(BackgroundJobStatus.Pending, store.GetStatus(jobId));
        store.SetStatus(jobId, BackgroundJobStatus.Done);
        Assert.Equal(BackgroundJobStatus.Done, store.GetStatus(jobId));
        Assert.Null(store.GetStatus(Guid.NewGuid()));
    }

    [Fact]
    public async Task Worker_ContinuesAfterFailedWorkItem()
    {
        var queue = new BackgroundTaskQueue();
        var store = new InMemoryJobStatusStore();
        var failedJob = store.CreateJob();
        var nextJob = store.CreateJob();
        var nextDone = new TaskCompletionSource();

        await queue.QueueAsync(_ =>
        {
            store.SetStatus(failedJob, BackgroundJobStatus.Failed);
            throw new InvalidOperationException("Simulated failure");
        });
        await queue.QueueAsync(_ =>
        {
            store.SetStatus(nextJob, BackgroundJobStatus.Done);
            nextDone.SetResult();
            return Task.CompletedTask;
        });

        var worker = new BackgroundTaskWorker(queue, NullLogger<BackgroundTaskWorker>.Instance);
        await worker.StartAsync(CancellationToken.None);
        await nextDone.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await worker.StopAsync(CancellationToken.None);

        Assert.Equal(BackgroundJobStatus.Failed, store.GetStatus(failedJob));
        Assert.Equal(BackgroundJobStatus.Done, store.GetStatus(nextJob));
    }
}
