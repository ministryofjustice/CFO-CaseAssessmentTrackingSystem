namespace Cfo.Cats.Domain.Entities;

public class ParticipantAccessAuditTrail
{
    public const int IdentifierMaxLength = 50;
    public const int JustificationMaxLength = 200;

    private ParticipantAccessAuditTrail(string requestType, string? participantId, string userId)
    {
        RequestType = requestType;
        ParticipantId = participantId;
        UserId = userId;
        AccessDate = DateTime.UtcNow;
    }

    public static ParticipantAccessAuditTrail Create(string requestType, string participantId, string userId) 
        => new ParticipantAccessAuditTrail(requestType, participantId, userId);

    /// <summary>
    /// Records a privileged lookup. The participant link is optional because the person
    /// searched for may not exist on CATS at all.
    /// </summary>
    public static ParticipantAccessAuditTrail CreatePrivileged(
        string requestType,
        string identifier,
        string justification,
        string? participantId,
        string userId)
        => new(requestType, participantId, userId)
        {
            Identifier = Truncate(identifier, IdentifierMaxLength),
            Justification = Truncate(justification, JustificationMaxLength)
        };

    public string RequestType {get ; private set;} 

    /// <summary>
    /// The participant accessed. Null when a privileged lookup matched no participant on CATS.
    /// </summary>
    public string? ParticipantId {get; private set; } 
    public string UserId {get; private set;} 
    public DateTime AccessDate {get; private set;} 

    /// <summary>
    /// The identifier that was searched for (privileged lookups only).
    /// </summary>
    public string? Identifier { get; private set; }

    /// <summary>
    /// The justification supplied for the lookup (privileged lookups only).
    /// </summary>
    public string? Justification { get; private set; }

    private static string Truncate(string value, int maxLength)
    {
        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}