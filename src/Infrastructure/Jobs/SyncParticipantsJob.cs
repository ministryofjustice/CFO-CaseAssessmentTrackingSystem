using Cfo.Cats.Application.Features.Participants.MessageBus;
using Quartz;
using Rebus.Bus;

namespace Cfo.Cats.Infrastructure.Jobs;

public class SyncParticipantsJob(
    ILogger<SyncParticipantsJob> logger,
    IUnitOfWork unitOfWork,
    IBus bus) : IJob
{

    private static readonly SemaphoreSlim _semaphore = new SemaphoreSlim(1, 1);

    public static readonly JobKey Key = new JobKey(name: nameof(SyncParticipantsJob));
    public static readonly string Description = "A job to synchronise participant information retrieved by the Candidate Service";

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
        using (logger.BeginScope(new Dictionary<string, object>
        {
                ["JobName"] = Key.Name,
                ["JobGroup"] = Key.Group ?? "Default",
                ["JobInstance"] = Guid.NewGuid().ToString()
        }))

        {
            if (context.RefireCount > 3)
            {
                logger.LogWarning("Quartz Job - {Key}: failed to complete within 3 tries, aborting...", Key.Name);
                return;
            }
        }

        if (await _semaphore.WaitAsync(TimeSpan.Zero, cancellationToken) == false)
        {
            // Job is already running, skip this execution
            logger.LogWarning("Quartz Job - {Key}: is already running. Skipping this call", Key.Name);
            return;
        }

        try
        {
            var participants = await unitOfWork.DbContext.Participants
                .AsNoTracking()
                .OrderBy(p => p.LastSyncDate)
                .Select(p => p.Id)
                .ToArrayAsync(cancellationToken);

            foreach (var participant in participants.Select(p => new SyncParticipantCommand(p)))
            {
                cancellationToken.ThrowIfCancellationRequested();
                // this is not ideal. We should be SENDING commands, not publishing them
                // but that is a wider architectural problem.
                await bus.Publish( participant );
            }

            logger.LogInformation("Sent request to sync {Participants} participants", participants.Length);

        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new JobExecutionException($"Quartz Job - {Key}: An unexpected error occurred executing job", ex)
                { RefireImmediately = true };
        }
        finally
        {
            _semaphore.Release();
        }

        logger.LogInformation($"Job {Key} completed");

    }

}
