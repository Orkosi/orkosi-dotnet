using System;
using System.Text.Json.Nodes;

namespace Orkosi;

/// <summary>The API answered with a status outside 2xx, or the call could not be made.</summary>
public class OrkosiException : Exception
{
    /// <summary>Creates the error of one failed call.</summary>
    /// <param name="message">What failed, for example <c>GET /products/999: 404 Product not found</c>.</param>
    /// <param name="status">The HTTP status, 0 when no answer arrived.</param>
    /// <param name="code">The stable machine code of the API, for example <c>NOT_FOUND</c>.</param>
    /// <param name="body">The answer as the API sent it.</param>
    /// <param name="requestId">The <c>X-Request-Id</c> header of the answer.</param>
    /// <param name="innerException">The failure underneath, when there is one.</param>
    public OrkosiException(
        string message,
        int status = 0,
        string? code = null,
        JsonNode? body = null,
        string? requestId = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        Status = status;
        Code = code;
        Body = body;
        RequestId = requestId;
    }

    /// <summary>The HTTP status, 0 when no answer arrived.</summary>
    public int Status { get; }

    /// <summary>The stable machine code of the API, for example <c>NOT_FOUND</c> or <c>VALIDATION_ERROR</c>.</summary>
    public string? Code { get; }

    /// <summary>
    /// The answer as the API sent it: the parsed JSON, a JSON string holding the text when the answer was not
    /// JSON (a gateway's page), null when it was empty.
    /// </summary>
    public JsonNode? Body { get; }

    /// <summary>The <c>X-Request-Id</c> of the answer, to quote when asking for support.</summary>
    public string? RequestId { get; }
}

/// <summary>No answer arrived: the network failed or the request ran past its timeout.</summary>
public sealed class OrkosiConnectionException : OrkosiException
{
    /// <summary>Creates the error of a call that got no answer.</summary>
    /// <param name="message">What failed, for example <c>GET /me: no answer within 60000 ms</c>.</param>
    /// <param name="innerException">The network or timeout failure underneath.</param>
    public OrkosiConnectionException(string message, Exception? innerException = null)
        : base(message, 0, "CONNECTION_ERROR", null, null, innerException)
    {
    }
}
