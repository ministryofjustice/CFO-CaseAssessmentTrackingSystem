namespace Cfo.Cats.Application.Common.Interfaces;

/// <summary>
/// A query that deliberately looks beyond the user's normal access (e.g. the advanced search) and
/// must therefore be justified and audited, whether or not the identifier belongs to a CATS participant.
/// Unlike <see cref="IAuditableRequest{TResponse}"/>, participant access validation is not applied
/// (the request's authorisation policy governs who may run it), and the audit is recorded before the
/// handler runs and cannot be skipped: if it cannot be written, the request fails.
/// </summary>
public interface IPrivilegedAuditableRequest<out TResponse>
    : IQuery<TResponse>
{
    /// <summary>
    /// The identifier being looked up (CATS Id, NOMIS number or CRN).
    /// </summary>
    string Identifier();

    /// <summary>
    /// The user supplied reason for the request, e.g. a call reference.
    /// </summary>
    string Justification();
}
