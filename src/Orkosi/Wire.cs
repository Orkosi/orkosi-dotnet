using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;

namespace Orkosi;

/// <summary>How values are written on the wire: the server address, route values, the query, JSON.</summary>
internal static class Wire
{
    private const string ApiPrefix = "/api/v1/public";

    /// <summary>The address of the API from a server address: https://orkosi.com gives https://orkosi.com/api/v1/public.</summary>
    internal static string ApiBase(string origin)
    {
        var clean = origin.Trim().TrimEnd('/');
        return clean.EndsWith(ApiPrefix, StringComparison.Ordinal) ? clean : clean + ApiPrefix;
    }

    /// <summary>A value placed in a route (an id or a slug), percent-encoded.</summary>
    internal static string PathValue(object value, [CallerArgumentExpression(nameof(value))] string? name = null)
    {
        if (value is null) throw new ArgumentNullException(name);
        if (value is not CancellationToken && TryScalar(ToNode(value), out var text) && text.Length > 0)
            return Uri.EscapeDataString(text);
        throw new ArgumentException("A route value must be a string or a number that is not empty.", name);
    }

    /// <summary>
    /// Query parameters as the API reads them: null values are left out, booleans are true or false, a list of
    /// scalars repeats the key, anything else (a map, a list of maps) is sent as one JSON string. The JSON form
    /// of a value decides which rule applies, so a number, a date or a Guid is written as JSON writes it.
    /// </summary>
    internal static string QueryString(IDictionary<string, object?>? query)
    {
        if (query is null) return "";
        var text = new StringBuilder();
        foreach (var pair in query)
        {
            if (pair.Value is null) continue;
            var node = ToNode(pair.Value);
            if (node is null) continue;
            if (TryScalar(node, out var scalar))
            {
                Append(text, pair.Key, scalar);
            }
            else if (node is JsonArray list && list.All(item => item is JsonValue))
            {
                foreach (var item in list)
                {
                    TryScalar(item, out var one);
                    Append(text, pair.Key, one);
                }
            }
            else
            {
                Append(text, pair.Key, node.ToJsonString());
            }
        }
        return text.ToString();
    }

    /// <summary>The JSON of an answer, or null when it has no content or is not JSON (a gateway's page or plain text).</summary>
    internal static JsonNode? ParseJson(string text)
    {
        if (text.Length == 0) return null;
        try
        {
            return JsonNode.Parse(text);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>The text of a JSON string or number that is not empty, else null.</summary>
    internal static string? Text(JsonNode? node)
    {
        var readable = node is JsonValue && node.GetValueKind() is JsonValueKind.String or JsonValueKind.Number;
        return readable && TryScalar(node, out var text) && text.Length > 0 ? text : null;
    }

    private static JsonNode? ToNode(object value)
    {
        return JsonSerializer.SerializeToNode(value, value.GetType());
    }

    private static bool TryScalar(JsonNode? node, out string text)
    {
        if (node is JsonValue value)
        {
            text = value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : value.ToJsonString();
            return true;
        }
        text = "";
        return false;
    }

    private static void Append(StringBuilder text, string key, string value)
    {
        text.Append(text.Length == 0 ? '?' : '&')
            .Append(Uri.EscapeDataString(key))
            .Append('=')
            .Append(Uri.EscapeDataString(value));
    }
}
