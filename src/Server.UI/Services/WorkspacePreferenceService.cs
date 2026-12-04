using Cfo.Cats.Application.Features.Identity.Queries;

namespace Cfo.Cats.Server.UI.Services;

/// <summary>
/// Service to notify components when the user's workspace preference (HomePage) changes
/// and to provide a single, shared way of reading the current, up-to-date preference.
/// </summary>
public interface IWorkspacePreferenceService
{
    /// <summary>
    /// Event raised when the user's workspace preference changes.
    /// </summary>
    event Action? OnWorkspacePreferenceChanged;

    /// <summary>
    /// Notifies all listeners that the workspace preference has changed.
    /// </summary>
    void NotifyWorkspacePreferenceChanged();

    /// <summary>
    /// Retrieves the current HomePage value for the signed-in user through the mediator pipeline.
    /// </summary>
    /// <param name="cancellationToken"></param>
    Task<string?> GetHomePageAsync(CancellationToken cancellationToken = default);
}

public class WorkspacePreferenceService(IMediator mediator) : IWorkspacePreferenceService
{
    public event Action? OnWorkspacePreferenceChanged;

    public void NotifyWorkspacePreferenceChanged() => OnWorkspacePreferenceChanged?.Invoke();

    public async Task<string?> GetHomePageAsync(CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetCurrentUserHomePage.Query(), cancellationToken);
        if (result.Succeeded is false)
        {
            throw new InvalidOperationException(result.ErrorMessage);
        }

        return result.Data;
    }
}
