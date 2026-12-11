namespace Cfo.Cats.Server.UI.Components;

public abstract class CatsComponentBase : OwningComponentBase
{
    private readonly CancellationTokenSource _cts = new();
    private readonly CancellationToken _componentCancellationToken;
    protected CancellationToken ComponentCancellationToken => _componentCancellationToken;
    
    [Inject]
    private IServiceProvider ServiceProvider { get; set; } = null!;

    private readonly List<IServiceScope> _scopes = new();
    private bool _disposed;

    [Parameter]
    public EventCallback OnUpdate { get; set; }

    protected CatsComponentBase() => _componentCancellationToken = _cts.Token;

    protected IMediator GetNewMediator()
    {
        // Create a new scope and return a new instance of IMediator
        var scope = ServiceProvider.CreateScope();
        _scopes.Add(scope);
        return scope.ServiceProvider.GetRequiredService<IMediator>();
    }

    protected override void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                _cts.Cancel();
                _cts.Dispose();
                
                // Dispose all scopes created for MediatR instances
                foreach (var scope in _scopes)
                {
                    scope.Dispose();
                }
                _scopes.Clear();
            }
            _disposed = true;
        }
        base.Dispose(disposing);
    }
    
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }
}
