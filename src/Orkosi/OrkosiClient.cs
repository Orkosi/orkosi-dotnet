using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace Orkosi;

/// <summary>
/// The client of the Orkosi API. One property per area of the API (<c>Products</c>, <c>Tasks</c>, <c>Social</c>,
/// <c>Ads</c> and more), one method per route; <c>RequestAsync</c> reaches a route this version does not name
/// yet. Create one and share it: it is safe to use from many threads.
/// </summary>
public sealed partial class OrkosiClient : IDisposable
{
    private const string DefaultOrigin = "https://orkosi.com";
    private const double MaxRetryWaitSeconds = 30;

    private readonly string? _apiKey;
    private readonly HttpClient _http;
    private readonly bool _ownsHttp;
    private readonly Func<TimeSpan, CancellationToken, Task> _delay;

    /// <summary>
    /// A client with the defaults: the key from <c>ORKOSI_API_KEY</c>, the server from <c>ORKOSI_API_URL</c>,
    /// then <c>https://orkosi.com</c>.
    /// </summary>
    public OrkosiClient()
        : this(new OrkosiOptions())
    {
    }

    /// <summary>A client with this API key and the defaults for everything else.</summary>
    /// <param name="apiKey">The API key (<c>ak_...</c>).</param>
    public OrkosiClient(string apiKey)
        : this(new OrkosiOptions { ApiKey = apiKey })
    {
    }

    /// <summary>A client with these options.</summary>
    /// <param name="options">The key, the server address, the timeout, the retries and the HTTP client to use.</param>
    public OrkosiClient(OrkosiOptions options)
    {
        if (options is null) throw new ArgumentNullException(nameof(options));
        if (options.Timeout <= TimeSpan.Zero && options.Timeout != System.Threading.Timeout.InfiniteTimeSpan)
            throw new ArgumentOutOfRangeException(nameof(options), "Timeout must be positive or Timeout.InfiniteTimeSpan.");

        _apiKey = FirstSet(options.ApiKey, Environment.GetEnvironmentVariable("ORKOSI_API_KEY"));
        BaseUrl = Wire.ApiBase(
            FirstSet(options.BaseUrl, Environment.GetEnvironmentVariable("ORKOSI_API_URL")) ?? DefaultOrigin);
        Timeout = options.Timeout;
        MaxRetries = Math.Max(0, options.MaxRetries);
        _delay = options.Delay ?? Task.Delay;

        if (options.HttpClient is not null)
        {
            _http = options.HttpClient;
            return;
        }
        // The client times each attempt itself, so the HttpClient it creates has no limit of its own.
        _http = options.HttpMessageHandler is null
            ? new HttpClient()
            : new HttpClient(options.HttpMessageHandler, disposeHandler: false);
        _http.Timeout = System.Threading.Timeout.InfiniteTimeSpan;
        _ownsHttp = true;
    }

    /// <summary>The address of the API every call goes to, for example <c>https://orkosi.com/api/v1/public</c>.</summary>
    public string BaseUrl { get; }

    /// <summary>The time one attempt may take.</summary>
    public TimeSpan Timeout { get; }

    /// <summary>The repeats after a rate limit, or after an unreachable gateway for a GET.</summary>
    public int MaxRetries { get; }

    /// <summary>
    /// One call to the API. The generated methods use it; it is also the way to reach a route this version of
    /// the library does not name yet.
    /// </summary>
    /// <param name="method">GET, POST, PATCH, PUT or DELETE.</param>
    /// <param name="path">The route under <c>/api/v1/public</c>, for example <c>/products</c>.</param>
    /// <param name="query">The query parameters, or null.</param>
    /// <param name="body">The JSON to send (an anonymous object, a dictionary, a JsonNode), or null for none.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The parsed JSON answer, or null when the answer is empty.</returns>
    /// <exception cref="OrkosiException">The API answered with a status outside 2xx, or no key is set.</exception>
    /// <exception cref="OrkosiConnectionException">No answer arrived: the network failed or the attempt timed out.</exception>
    public Task<JsonNode?> RequestAsync(
        string method,
        string path,
        IDictionary<string, object?>? query = null,
        object? body = null,
        CancellationToken cancellationToken = default)
    {
        return RequestAsync(method, path, query, body, true, cancellationToken);
    }

    /// <summary>
    /// One call to the API, saying whether it carries the key: <paramref name="auth"/> is false for the routes
    /// that take none (signup, health, the OpenAPI document, the free tool list).
    /// </summary>
    /// <param name="method">GET, POST, PATCH, PUT or DELETE.</param>
    /// <param name="path">The route under <c>/api/v1/public</c>, for example <c>/health</c>.</param>
    /// <param name="query">The query parameters, or null.</param>
    /// <param name="body">The JSON to send (an anonymous object, a dictionary, a JsonNode), or null for none.</param>
    /// <param name="auth">Whether the call needs the API key. False sends no Authorization header.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The parsed JSON answer, or null when the answer is empty.</returns>
    /// <exception cref="OrkosiException">The API answered with a status outside 2xx, or the key is needed and not set.</exception>
    /// <exception cref="OrkosiConnectionException">No answer arrived: the network failed or the attempt timed out.</exception>
    public async Task<JsonNode?> RequestAsync(
        string method,
        string path,
        IDictionary<string, object?>? query,
        object? body,
        bool auth,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(method)) throw new ArgumentException("The HTTP method is missing.", nameof(method));
        if (path is null) throw new ArgumentNullException(nameof(path));
        if (body is CancellationToken)
            throw new ArgumentException(
                "A CancellationToken was passed as the body: pass it by name (cancellationToken: token).",
                nameof(body));
        if (auth && _apiKey is null)
            throw new OrkosiException(
                "No API key: pass it to OrkosiClient or set ORKOSI_API_KEY. See https://orkosi.com/docs/ai-agents for how to get one.",
                code: "NO_API_KEY");

        var verb = method.Trim().ToUpperInvariant();
        var route = path.StartsWith('/') ? path : "/" + path;
        var url = BaseUrl + route + Wire.QueryString(query);
        var payload = body is null ? null : JsonSerializer.SerializeToUtf8Bytes(body, body.GetType());
        var safe = verb == "GET";

        for (var attempt = 0; ; attempt++)
        {
            var last = attempt >= MaxRetries;
            Answer answer;
            try
            {
                answer = await SendOnceAsync(verb, url, payload, auth, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception cause) when (cause is HttpRequestException or IOException or TimeoutException)
            {
                // A request that never got an answer is repeated only when repeating it cannot act twice.
                if (safe && !last)
                {
                    await _delay(RetryWait(null, attempt), cancellationToken).ConfigureAwait(false);
                    continue;
                }
                throw new OrkosiConnectionException($"{verb} {route}: {cause.Message}", cause);
            }

            // Answers that mean "not processed, try again": the rate limit, and a gateway that did not reach the API.
            var retryable = answer.Status == 429 || (safe && answer.Status is 502 or 503 or 504);
            if (retryable && !last)
            {
                await _delay(RetryWait(answer.RetryAfter, attempt), cancellationToken).ConfigureAwait(false);
                continue;
            }
            return ReadAnswer(answer, verb, route);
        }
    }

    /// <summary>Releases the HTTP client this client created. One passed in through the options is left alone.</summary>
    public void Dispose()
    {
        if (_ownsHttp) _http.Dispose();
    }

    private static string? FirstSet(string? first, string? second)
    {
        if (!string.IsNullOrEmpty(first)) return first;
        return string.IsNullOrEmpty(second) ? null : second;
    }

    /// <summary>The Retry-After header in seconds when present, else 0.5 s doubling; never more than 30 s.</summary>
    private static TimeSpan RetryWait(string? retryAfter, int attempt)
    {
        var read = double.TryParse(retryAfter, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds);
        if (!read || !double.IsFinite(seconds)) seconds = 0.5 * Math.Pow(2, attempt);
        return TimeSpan.FromSeconds(Math.Min(Math.Max(seconds, 0), MaxRetryWaitSeconds));
    }

    private static string? Header(HttpResponseMessage response, string name)
    {
        return response.Headers.TryGetValues(name, out var values) ? values.FirstOrDefault() : null;
    }

    private async Task<Answer> SendOnceAsync(
        string verb,
        string url,
        byte[]? payload,
        bool auth,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(new HttpMethod(verb), url);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue("orkosi-dotnet", OrkosiVersion.Version));
        if (auth) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        if (payload is not null)
        {
            request.Content = new ByteArrayContent(payload);
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        }

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        if (Timeout != System.Threading.Timeout.InfiniteTimeSpan) limit.CancelAfter(Timeout);
        try
        {
            using var response = await _http.SendAsync(request, limit.Token).ConfigureAwait(false);
            var text = await response.Content.ReadAsStringAsync(limit.Token).ConfigureAwait(false);
            return new Answer(
                (int)response.StatusCode,
                response.ReasonPhrase,
                text,
                Header(response, "X-Request-Id"),
                Header(response, "Retry-After"));
        }
        catch (OperationCanceledException cause) when (!cancellationToken.IsCancellationRequested)
        {
            // The caller did not cancel, so a clock did: this attempt's own, or the one of a passed-in HttpClient.
            var why = limit.IsCancellationRequested
                ? "no answer within " + Timeout.TotalMilliseconds.ToString("0", CultureInfo.InvariantCulture) + " ms"
                : "the HTTP client timed out";
            throw new TimeoutException(why, cause);
        }
    }

    private static JsonNode? ReadAnswer(Answer answer, string verb, string route)
    {
        var json = Wire.ParseJson(answer.Text);
        if (answer.Status is >= 200 and < 300) return json;

        // The public API answers { error, code }; a gateway in front of it may answer { error: { message, code } } or text.
        var root = json as JsonObject;
        var nested = root?["error"] as JsonObject;
        var message = Wire.Text(nested?["message"]) ?? Wire.Text(root?["error"]) ?? answer.Reason;
        if (string.IsNullOrEmpty(message)) message = "request failed";
        var body = json ?? (answer.Text.Length > 0 ? JsonValue.Create(answer.Text) : null);
        throw new OrkosiException(
            $"{verb} {route}: {answer.Status.ToString(CultureInfo.InvariantCulture)} {message}",
            answer.Status,
            Wire.Text(nested?["code"]) ?? Wire.Text(root?["code"]),
            body,
            answer.RequestId);
    }

    private readonly record struct Answer(int Status, string? Reason, string Text, string? RequestId, string? RetryAfter);
}
