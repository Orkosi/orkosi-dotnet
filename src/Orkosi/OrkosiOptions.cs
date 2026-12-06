using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Orkosi;

/// <summary>The settings of an <see cref="OrkosiClient"/>. Every one has a default.</summary>
public sealed class OrkosiOptions
{
    /// <summary>The API key (<c>ak_...</c>). Defaults to the <c>ORKOSI_API_KEY</c> environment variable.</summary>
    public string? ApiKey { get; set; }

    /// <summary>
    /// The server address, an origin such as <c>https://orkosi.com</c>: the library appends <c>/api/v1/public</c>
    /// unless the address already ends with it. Defaults to the <c>ORKOSI_API_URL</c> environment variable, then
    /// <c>https://orkosi.com</c>.
    /// </summary>
    public string? BaseUrl { get; set; }

    /// <summary>
    /// The time one attempt may take. Default 60 seconds; <see cref="System.Threading.Timeout.InfiniteTimeSpan"/>
    /// for no limit.
    /// </summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(60);

    /// <summary>
    /// The repeats after a rate limit (429, any call) or after an unreachable gateway or a network failure
    /// (502, 503, 504: GET only). Default 2; 0 for none.
    /// </summary>
    public int MaxRetries { get; set; } = 2;

    /// <summary>
    /// An <see cref="System.Net.Http.HttpClient"/> to send with instead of the one the client creates. It stays
    /// yours: the client never disposes it.
    /// </summary>
    public HttpClient? HttpClient { get; set; }

    /// <summary>
    /// A handler for the <see cref="System.Net.Http.HttpClient"/> the client creates, for a proxy or for a fake
    /// in tests. It stays yours: the client never disposes it. Ignored when <see cref="HttpClient"/> is set.
    /// </summary>
    public HttpMessageHandler? HttpMessageHandler { get; set; }

    /// <summary>
    /// The wait between two attempts. Defaults to <c>Task.Delay</c>; tests replace it to run without waiting.
    /// </summary>
    public Func<TimeSpan, CancellationToken, Task>? Delay { get; set; }
}
