using System.Net;

namespace Orkosi.Tests;

/// <summary>One answer of the fake server. A status of 204 has no content.</summary>
internal sealed record Answer(int Status = 200, string Body = "{\"data\":{}}")
{
    public Dictionary<string, string> Headers { get; init; } = new();

    /// <summary>Never answer: wait until the attempt is cancelled.</summary>
    public bool Hang { get; init; }
}

/// <summary>What the client sent in one attempt.</summary>
internal sealed record Call(
    string Method,
    string Url,
    string? Authorization,
    string UserAgent,
    string Accept,
    string? ContentType,
    string? Body);

/// <summary>
/// A handler that records what it was asked and answers from a queue, so the tests never touch the network.
/// An entry is an <see cref="Answer"/> or an exception to throw; the last entry is repeated.
/// </summary>
internal sealed class FakeHandler : HttpMessageHandler
{
    private readonly Queue<object> _answers;

    public FakeHandler(params object[] answers)
    {
        _answers = new Queue<object>(answers.Length == 0 ? new object[] { new Answer() } : answers);
    }

    public List<Call> Calls { get; } = new();

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        Calls.Add(new Call(
            request.Method.Method,
            request.RequestUri!.AbsoluteUri,
            request.Headers.Authorization?.ToString(),
            request.Headers.UserAgent.ToString(),
            request.Headers.Accept.ToString(),
            request.Content?.Headers.ContentType?.ToString(),
            request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken)));

        var next = _answers.Count > 1 ? _answers.Dequeue() : _answers.Peek();
        if (next is Exception failure) throw failure;
        var answer = (Answer)next;
        if (answer.Hang) await Task.Delay(Timeout.Infinite, cancellationToken);

        var response = new HttpResponseMessage((HttpStatusCode)answer.Status);
        if (answer.Status != 204) response.Content = new StringContent(answer.Body);
        foreach (var header in answer.Headers) response.Headers.TryAddWithoutValidation(header.Key, header.Value);
        return response;
    }
}
