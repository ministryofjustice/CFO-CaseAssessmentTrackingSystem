namespace Cfo.Cats.Application.Pipeline;

public sealed class AccessAuditingBehaviour<TQuery, TResponse>(
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUserService)
    : IQueryPipelineBehavior<TQuery, TResponse>
    where TQuery : IQuery<TResponse>
{
    public async Task<TResponse> Handle(
        TQuery query,
        QueryHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var span = SentrySdk.GetSpan()?
            .StartChild("auditing", "Participant access auditing");

        if (query is IPrivilegedAuditableRequest<TResponse> privilegedRequest)
        {
            // Unlike participant access auditing this fails closed: a privileged lookup
            // must not go ahead if it cannot be recorded.
            await RecordPrivilegedRequestAsync(privilegedRequest, cancellationToken);
            span?.Finish();
            return await next();
        }

        var response = await next();
        try
        {
            if (query is not IAuditableRequest<TResponse> auditableRequest)
            {
                return response;
            }

            var currentUser = currentUserService.UserId ?? Guid.Empty.ToString();
            var participantId = auditableRequest.Identifier();

            // Check the participant exists before writing an audit trail with a participant foreign key.
            var exists = await unitOfWork.DbContext.Participants
                .AnyAsync(p => p.Id == participantId, cancellationToken);

            if (exists)
            {
                var auditEntry = ParticipantAccessAuditTrail.Create(
                    typeof(TQuery).FullName!.Split('.').Last(),
                    participantId,
                    currentUser);

                unitOfWork.DbContext.AccessAuditTrails.Add(auditEntry);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            span?.SetExtra("AuditError", ex.Message);
        }
        finally
        {
            span?.Finish();
        }

        return response;
    }

    private async Task RecordPrivilegedRequestAsync(
        IPrivilegedAuditableRequest<TResponse> request,
        CancellationToken cancellationToken)
    {
        var userId = currentUserService.UserId ?? Guid.Empty.ToString();
        var requestType = typeof(TQuery).FullName!.Split('.').Last();
        var identifier = request.Identifier().Trim().ToUpperInvariant();
        var justification = request.Justification();

        // The person looked up may be a participant (by CATS Id or an external identifier) or may not
        // exist on CATS at all. Either way the lookup is recorded, linked to any matching participants.
        var participantIds = await unitOfWork.DbContext.Participants
            .AsNoTracking()
            .Where(p => p.Id == identifier || p.ExternalIdentifiers.Any(ei => ei.Value == identifier))
            .Select(p => (string?)p.Id)
            .ToListAsync(cancellationToken);

        if (participantIds.Count == 0)
        {
            participantIds.Add(null);
        }

        foreach (var participantId in participantIds)
        {
            unitOfWork.DbContext.AccessAuditTrails.Add(
                ParticipantAccessAuditTrail.CreatePrivileged(
                    requestType,
                    identifier,
                    justification,
                    participantId,
                    userId));
        }
    }
}
