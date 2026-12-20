using Cfo.Cats.Application.Features.Documents.IntegrationEvents;
using Cfo.Cats.Application.Features.Participants.Queries;
using Cfo.Cats.Domain.Entities.Documents;
using Newtonsoft.Json;
using Rebus.Handlers;

namespace Cfo.Cats.Application.Features.Documents.IntegrationEventHandlers;

public class DocumentExportParticipantNeedsSummaryIntegrationEventConsumer(
    IUnitOfWork unitOfWork,
    IExcelService excelService,
    IUploadService uploadService,
    IDomainEventDispatcher domainEventDispatcher,
    ILogger<DocumentExportParticipantNeedsSummaryIntegrationEventConsumer> logger) : IHandleMessages<ExportDocumentIntegrationEvent>
{
    public async Task Handle(ExportDocumentIntegrationEvent context)
    {
        if (context.Key != DocumentTemplate.ParticipantNeedsSummary.Name)
        {
            logger.LogDebug("Export document not supported by this handler");
            return;
        }

        var document = await unitOfWork.DbContext.GeneratedDocuments.FindAsync(context.DocumentId);

        if (document is null)
        {
            logger.LogError("Export participant needs summary document event raised for a document that does not exist. ({DocumentId})", context.DocumentId);
            return;
        }

        try
        {
            var filter = JsonConvert.DeserializeObject<ParticipantNeedsWithPagination.Query>(context.SearchCriteria!)
                ?? throw new Exception();

            // Hack: call handler directly (skips Authorization pipeline, as we're outside of the HttpContext).
            var data = await new ParticipantNeedsSummary.Handler(unitOfWork)
                .Handle(new ParticipantNeedsSummary.Query { Filter = filter }, CancellationToken.None);

            if (!data.Succeeded || data.Data is null)
            {
                throw new ApplicationException("Failed to fetch participant needs summary data");
            }

            var rows = data.Data.Questions
                .SelectMany(q => q.Options.Select(o => (Question: q, Option: o)));

            var dataToColumnMapper = new Dictionary<string, Func<(ParticipantNeedsSummary.QuestionSummary Question, ParticipantNeedsSummary.OptionCount Option), object?>>
            {
                { "Source", row => row.Question.Source.GetDescription() },
                { "Section", row => row.Question.Section },
                { "Code", row => row.Question.Code },
                { "Question", row => row.Question.Question },
                { "Answer", row => row.Option.Option },
                { "Count", row => row.Option.Count },
                { "Respondents", row => row.Question.Respondents },
                { "Percentage", row => row.Question.Respondents == 0 ? 0 : Math.Round(row.Option.Count * 100.0 / row.Question.Respondents, 1) },
            };

            var results = await excelService.ExportAsync(rows, dataToColumnMapper, "Summary");

            var uploadRequest = new UploadRequest(document.Title!, UploadType.Document, results);

            var result = await uploadService.UploadAsync($"MyDocuments/{context.UserId}", uploadRequest);

            if (result.Succeeded)
            {
                document
                    .WithStatus(DocumentStatus.Available)
                    .SetURL(result);
            }
            else
            {
                logger.LogError("Failed to upload participant needs summary document {DocumentId}: {Errors}", context.DocumentId, string.Join(", ", result.Errors));
                document.WithStatus(DocumentStatus.Error);
            }

            await domainEventDispatcher.DispatchEventsAsync(unitOfWork.DbContext, CancellationToken.None);
            await unitOfWork.CommitTransactionAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error exporting participant needs summary document {DocumentId}: {ErrorMessage}", context.DocumentId, ex.Message);
            document.WithStatus(DocumentStatus.Error);
            await unitOfWork.CommitTransactionAsync();
        }
    }
}
