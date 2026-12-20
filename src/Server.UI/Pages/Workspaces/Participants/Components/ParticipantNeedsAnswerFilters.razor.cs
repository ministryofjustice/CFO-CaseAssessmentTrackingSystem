using Cfo.Cats.Application.Features.Participants.DTOs;
using Cfo.Cats.Application.Features.Participants.Specifications;

namespace Cfo.Cats.Server.UI.Pages.Workspaces.Participants.Components;

public partial class ParticipantNeedsAnswerFilters
{
    private readonly List<QuestionAnswerFilter> _rows = [];
    private QuestionAnswerFilter[] _applied = [];

    /// <summary>
    /// The initial set of (complete) filters.
    /// </summary>
    [Parameter]
    public QuestionAnswerFilter[] Filters { get; set; } = [];

    /// <summary>
    /// Raised with the complete filters whenever they change. Rows without both a question and at least one answer are ignored.
    /// </summary>
    [Parameter]
    public EventCallback<QuestionAnswerFilter[]> FiltersChanged { get; set; }

    /// <summary>
    /// Prevents changes, e.g. while the results for the current filters are loading.
    /// </summary>
    [Parameter]
    public bool Disabled { get; set; }

    protected override void OnParametersSet()
    {
        // Only re-sync when the parent supplies filters we did not raise ourselves (e.g. restored from
        // session storage after the first render, or cleared), so incomplete rows being edited are kept.
        if (ReferenceEquals(Filters, _applied))
        {
            return;
        }

        _applied = Filters;
        _rows.Clear();
        _rows.AddRange(Filters.Select(f => new QuestionAnswerFilter { Source = f.Source, QuestionCode = f.QuestionCode, Answers = [.. f.Answers] }));
    }

    /// <summary>
    /// Removes all rows, including incomplete ones, without raising <see cref="FiltersChanged"/>.
    /// </summary>
    public void Reset()
    {
        _rows.Clear();
        _applied = [];
        StateHasChanged();
    }

    private static Task<IEnumerable<NeedsQuestionInfo>> SearchQuestions(string? text, CancellationToken cancellationToken)
    {
        IEnumerable<NeedsQuestionInfo> questions = NeedsQuestionCatalogue.Questions;

        if (string.IsNullOrWhiteSpace(text) is false)
        {
            questions = questions.Where(q =>
                q.Code.Contains(text, StringComparison.OrdinalIgnoreCase)
                || q.Question.Contains(text, StringComparison.OrdinalIgnoreCase)
                || q.Section.Contains(text, StringComparison.OrdinalIgnoreCase)
                || q.Source.GetDescription().Contains(text, StringComparison.OrdinalIgnoreCase));
        }

        return Task.FromResult(questions);
    }

    private Task OnQuestionChanged(QuestionAnswerFilter row, NeedsQuestionInfo? question)
    {
        if (row.Source != question?.Source || row.QuestionCode != question?.Code)
        {
            row.Source = question?.Source;
            row.QuestionCode = question?.Code;
            row.Answers = [];
        }

        return NotifyIfChanged();
    }

    private Task OnAnswersChanged(QuestionAnswerFilter row, IEnumerable<string?> answers)
    {
        var options = NeedsQuestionCatalogue.Find(row.Source, row.QuestionCode)?.Options ?? [];

        // Keep the answers in the question's option order so the applied filters are stable.
        row.Answers = options.Where(o => answers.Contains(o)).ToArray();
        return NotifyIfChanged();
    }

    private void AddRow() => _rows.Add(new QuestionAnswerFilter());

    private Task RemoveRow(QuestionAnswerFilter row)
    {
        _rows.Remove(row);
        return NotifyIfChanged();
    }

    private Task ClearRows()
    {
        _rows.Clear();
        return NotifyIfChanged();
    }

    private async Task NotifyIfChanged()
    {
        var complete = _rows
            .Where(r => r.Source is not null && string.IsNullOrEmpty(r.QuestionCode) is false && r.Answers.Length > 0)
            .Select(r => new QuestionAnswerFilter { Source = r.Source, QuestionCode = r.QuestionCode, Answers = [.. r.Answers] })
            .ToArray();

        var unchanged = complete.Length == _applied.Length
            && complete.Zip(_applied).All(p => p.First.Source == p.Second.Source && p.First.QuestionCode == p.Second.QuestionCode && p.First.Answers.SequenceEqual(p.Second.Answers));

        if (unchanged)
        {
            return;
        }

        _applied = complete;
        await FiltersChanged.InvokeAsync(complete);
    }
}
