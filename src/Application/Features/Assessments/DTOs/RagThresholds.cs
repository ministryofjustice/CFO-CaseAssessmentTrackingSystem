namespace Cfo.Cats.Application.Features.Assessments.DTOs;

/// <summary>
/// Boundaries used to translate a pathway score into a RAG rating.
/// Red: 0 &lt;= score &lt; <see cref="Red"/>.
/// Amber: <see cref="Red"/> &lt;= score &lt;= <see cref="Amber"/>.
/// Green: score &gt; <see cref="Amber"/>.
/// A negative score means the pathway has not been scored.
/// </summary>
public static class RagThresholds
{
    public const double Red = 10;
    public const double Amber = 25;
}
