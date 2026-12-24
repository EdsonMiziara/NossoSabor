namespace NossoSabor.Infrastructure.Geocoding;

/// <summary>Espaça as consultas ao Nominatim, que aceita no máximo uma por segundo em todo o aplicativo.</summary>
internal sealed class RequestPacer(TimeProvider clock) : IDisposable
{
    // Um pouco mais que 1 s, porque os relógios dos dois lados não são exatos.
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(1100);

    private readonly SemaphoreSlim _turn = new(1, 1);
    private long? _lastRequest;

    public async Task WaitForTurnAsync(CancellationToken cancellationToken)
    {
        await _turn.WaitAsync(cancellationToken);
        try
        {
            if (_lastRequest is { } last && Interval - clock.GetElapsedTime(last) is { Ticks: > 0 } remaining)
                await Task.Delay(remaining, clock, cancellationToken);

            _lastRequest = clock.GetTimestamp();
        }
        finally
        {
            _turn.Release();
        }
    }

    public void Dispose() => _turn.Dispose();
}
