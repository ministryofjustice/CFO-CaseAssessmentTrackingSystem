namespace Cfo.Cats.Application.Features.QualityAssurance.DTOs;

public record ServiceDeskProcessedTodayDto
{
    public ProcessedCountDto EnrolmentQa1 { get; init; } = new();
    public ProcessedCountDto EnrolmentQa2 { get; init; } = new();
    public ProcessedCountDto EnrolmentEscalation { get; init; } = new();
    public ProcessedCountDto ActivityQa1 { get; init; } = new();
    public ProcessedCountDto ActivityQa2 { get; init; } = new();
    public ProcessedCountDto ActivityEscalation { get; init; } = new();
}

public record ProcessedCountDto
{
    public int Mine { get; init; }
    public int Team { get; init; }
}
