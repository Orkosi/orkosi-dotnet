# Orkosi .NET library

The official .NET library for the [Orkosi](https://orkosi.com) API. Create products, run tasks, publish to social
networks, manage ads and read analytics from your own code or from an agent you run.

- No dependencies beyond the base class library (`System.Net.Http`, `System.Text.Json`). .NET 8 or later.
- Async methods with a `CancellationToken`; answers are `System.Text.Json.Nodes.JsonNode`.
- Every route of the public API is a method: see the [method reference](API.md).

## Install

The `Orkosi` package is not on NuGet yet. Until it is, use this repository directly. Either reference the project:

```bash
git clone https://github.com/Orkosi/orkosi-dotnet.git
dotnet add reference path/to/orkosi-dotnet/src/Orkosi/Orkosi.csproj
```

or build the package yourself and install it from a local folder:

```bash
dotnet pack path/to/orkosi-dotnet/src/Orkosi -c Release -o ./packages
dotnet new nugetconfig
dotnet nuget add source "$PWD/packages" --name orkosi-local --configfile nuget.config
dotnet add package Orkosi --version 0.1.0
```

## First call

Get an API key ([how](https://orkosi.com/docs/ai-agents)) and keep it in the `ORKOSI_API_KEY` environment variable.

```csharp
using Orkosi;

using var orkosi = new OrkosiClient(); // reads ORKOSI_API_KEY

var me = await orkosi.Account.MeAsync();
Console.WriteLine(me?["data"]);

var products = await orkosi.Products.ListProductsAsync(new Dictionary<string, object?> { ["limit"] = 10 });

var task = await orkosi.Tasks.CreateTaskAsync(new
{
    product_id = products?["data"]?[0]?["id"],
    title = "Add a pricing page with three plans",
});
Console.WriteLine($"{task?["data"]?["id"]} {task?["data"]?["status"]}");
```

The key can also be passed in:

```csharp
var orkosi = new OrkosiClient(Environment.GetEnvironmentVariable("ORKOSI_API_KEY")!);
```

## How a method is shaped

One property per area of the API (`Account`, `Products`, `Tasks`, `Social`, `Ads`, `Billing`, `Bookings`, `Radar`,
`Tools` and more), one method per route. The arguments are always in the same order:

1. the values of the route, in order (`GetProductAsync(id)`, `UpdateAdSetAsync(id, setId, body)`): a string or a
   number;
2. `body`, the JSON to send, when the route takes one: an anonymous object, a dictionary or a `JsonNode`, written
   with `System.Text.Json`, so name the properties as the API does (`product_id`);
3. `query`, the query parameters, when the route has any: an `IDictionary<string, object?>`;
4. `cancellationToken`, optional, on every method.

Every method returns a `Task<JsonNode?>` of the parsed JSON answer, as the API sent it: `{ data, meta }` for a
list, `{ data }` for one item, and null when the answer is empty.

```csharp
await orkosi.Social.CreateSocialPostAsync(new { content = "We are live", platforms = new[] { "linkedin" } });
await orkosi.Products.GetProductAnalyticsAsync(42, new Dictionary<string, object?> { ["period"] = "30d" });
```

A route this version does not name yet is one call away:

```csharp
await orkosi.RequestAsync("GET", "/products", new Dictionary<string, object?> { ["limit"] = 1 });
```

## Errors

A status outside 2xx throws an `OrkosiException`:

```csharp
try
{
    await orkosi.Products.GetProductAsync(999);
}
catch (OrkosiException err)
{
    _ = err.Status; // 404
    _ = err.Code; // "NOT_FOUND", the stable code of the API
    _ = err.Message; // "GET /products/999: 404 Product not found"
    _ = err.RequestId; // quote it when you ask for support
    _ = err.Body; // the answer as the API sent it, a JsonNode
}
```

When no answer arrives (network, timeout) the error is an `OrkosiConnectionException`, a kind of `OrkosiException`
with status 0. A call that needs a key and has none fails before it is sent, with the code `NO_API_KEY`. A call you
cancel through its `CancellationToken` throws `OperationCanceledException`, as everywhere in .NET.

## Configuration

```csharp
var orkosi = new OrkosiClient(new OrkosiOptions
{
    ApiKey = "ak_...", // default: ORKOSI_API_KEY
    BaseUrl = "https://orkosi.com", // default: ORKOSI_API_URL, then https://orkosi.com
    Timeout = TimeSpan.FromSeconds(60), // per attempt
    MaxRetries = 2, // see below
    HttpClient = null, // bring your own HttpClient, or a handler with HttpMessageHandler
});
```

Retries: a rate limit (429) is waited out and repeated for any call, following the `Retry-After` header. An
unreachable gateway (502, 503, 504) or a network failure is repeated for a read (GET) only, so a write is never
sent twice.

Create one client and share it; it is safe to use from many threads. Disposing it releases the `HttpClient` it
created, never one you passed in.

## Other ways to use Orkosi

- From an AI assistant: the [MCP server](https://orkosi.com/build-with) at `https://orkosi.com/api/v1/public/mcp`.
- The API document: [OpenAPI 3.1](https://orkosi.com/api/v1/public/openapi.json).
- Documentation: [orkosi.com/docs](https://orkosi.com/docs).

## Support

Questions and problems: [orkosi.com/support](https://orkosi.com/support). Service state:
[status.orkosi.com](https://status.orkosi.com).

## License

[MIT](LICENSE)
