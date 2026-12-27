using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace AppointMe.Api.Tests;

internal sealed class CapturingResponseFeature : IHttpResponseFeature
{
    private readonly List<(Func<object, Task> Callback, object State)> _onStartingCallbacks = [];

    public int StatusCode { get; set; } = StatusCodes.Status200OK;
    public string? ReasonPhrase { get; set; }
    public IHeaderDictionary Headers { get; set; } = new HeaderDictionary();
    public Stream Body { get; set; } = Stream.Null;
    public bool HasStarted { get; private set; }

    public void OnStarting(Func<object, Task> callback, object state) => _onStartingCallbacks.Add((callback, state));

    public void OnCompleted(Func<object, Task> callback, object state)
    {
    }

    public async Task FireOnStartingAsync()
    {
        foreach (var (callback, state) in _onStartingCallbacks)
        {
            await callback(state);
        }

        HasStarted = true;
    }
}
