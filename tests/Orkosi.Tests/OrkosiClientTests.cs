using System.Reflection;
using System.Text.Json.Nodes;
using System.Web;

// The tests that read the environment change it for a moment, so no two tests run at the same time.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Orkosi.Tests;

public class OrkosiClientTests
{
    private const string Api = "https://orkosi.com/api/v1/public";
    private readonly List<TimeSpan> _waits = new();

    public OrkosiClientTests()
    {
        // The address under test is always the default or the one a test passes, whatever the machine has set.
        Environment.SetEnvironmentVariable("ORKOSI_API_URL", null);
    }

    /// <summary>A client on the fake server, with a key, that records its retry waits instead of sleeping.</summary>
    private OrkosiClient Client(FakeHandler handler, Action<OrkosiOptions>? configure = null)
    {
        var options = new OrkosiOptions
        {
            ApiKey = "ak_test",
            HttpMessageHandler = handler,
            Delay = (wait, _) =>
            {
                _waits.Add(wait);
                return Task.CompletedTask;
            },
        };
        configure?.Invoke(options);
        return new OrkosiClient(options);
    }

    private static string Json(JsonNode? node) => node?.ToJsonString() ?? "null";

    [Fact]
    public async Task A_call_carries_the_key_the_library_name_and_the_route_under_the_api_prefix()
    {
        var handler = new FakeHandler(new Answer(Body: "{\"data\":{\"plan\":\"free\"}}"));
        var answer = await Client(handler).Account.MeAsync();

        Assert.Equal("free", answer?["data"]?["plan"]?.GetValue<string>());
        var call = Assert.Single(handler.Calls);
        Assert.Equal($"{Api}/me", call.Url);
        Assert.Equal("GET", call.Method);
        Assert.Equal("Bearer ak_test", call.Authorization);
        Assert.Matches(@"^orkosi-dotnet/\d+\.\d+\.\d+$", call.UserAgent);
        Assert.Equal($"orkosi-dotnet/{OrkosiVersion.Version}", call.UserAgent);
        Assert.Equal("application/json", call.Accept);
        Assert.Null(call.Body);
        Assert.Null(call.ContentType);
    }

    [Fact]
    public async Task Route_values_are_percent_encoded_in_route_order()
    {
        var handler = new FakeHandler();
        var orkosi = Client(handler);

        await orkosi.Products.GetProductAsync("a/b c");
        await orkosi.Products.GetProductAsync(42);
        await orkosi.Ads.UpdateAdSetAsync(7L, "s?1", new { name = "Lookalike" });

        Assert.Equal($"{Api}/products/a%2Fb%20c", handler.Calls[0].Url);
        Assert.Equal($"{Api}/products/42", handler.Calls[1].Url);
        Assert.Equal($"{Api}/ads/campaigns/7/adsets/s%3F1", handler.Calls[2].Url);
        Assert.Equal("PATCH", handler.Calls[2].Method);

        await Assert.ThrowsAsync<ArgumentNullException>(() => orkosi.Products.GetProductAsync(null!));
        await Assert.ThrowsAsync<ArgumentException>(() => orkosi.Products.GetProductAsync(""));
        await Assert.ThrowsAsync<ArgumentException>(() => orkosi.Products.GetProductAsync(new { id = 1 }));
        Assert.Equal(3, handler.Calls.Count);
    }

    [Fact]
    public async Task The_query_follows_the_three_rules()
    {
        var handler = new FakeHandler();
        await Client(handler).Products.ListProductsAsync(new Dictionary<string, object?>
        {
            ["limit"] = 5,
            ["status"] = null,
            ["archived"] = false,
            ["live"] = true,
            ["tag"] = new[] { "a", "b" },
            ["ids"] = new List<int> { 1, 2 },
            ["filters"] = new[] { new { dim = "page" } },
            ["where"] = new Dictionary<string, object> { ["plan"] = "free" },
            ["q"] = "a b&c",
            ["ratio"] = 0.5,
        });

        var url = new Uri(Assert.Single(handler.Calls).Url);
        Assert.Equal("/api/v1/public/products", url.AbsolutePath);
        var query = HttpUtility.ParseQueryString(url.Query);
        Assert.Equal("5", query["limit"]);
        Assert.DoesNotContain("status", query.AllKeys);
        Assert.Equal("false", query["archived"]);
        Assert.Equal("true", query["live"]);
        Assert.Equal(new[] { "a", "b" }, query.GetValues("tag"));
        Assert.Equal(new[] { "1", "2" }, query.GetValues("ids"));
        Assert.Equal("[{\"dim\":\"page\"}]", query["filters"]);
        Assert.Equal("{\"plan\":\"free\"}", query["where"]);
        Assert.Equal("a b&c", query["q"]);
        Assert.Equal("0.5", query["ratio"]);
        Assert.Contains("q=a%20b%26c", url.Query);
    }

    [Fact]
    public async Task A_call_without_query_values_has_no_question_mark()
    {
        var handler = new FakeHandler();
        var orkosi = Client(handler);
        await orkosi.Products.ListProductsAsync();
        await orkosi.Products.ListProductsAsync(new Dictionary<string, object?> { ["status"] = null });
        Assert.All(handler.Calls, call => Assert.Equal($"{Api}/products", call.Url));
    }

    [Fact]
    public async Task The_body_is_json_from_an_anonymous_object_a_dictionary_or_a_json_node()
    {
        var handler = new FakeHandler();
        var orkosi = Client(handler);

        await orkosi.Products.UpdateProductAsync("p1", new { name = "Shop", tags = new[] { "a" } });
        await orkosi.Products.UpdateProductAsync("p1", new Dictionary<string, object?> { ["name"] = "Shop", ["plan"] = null });
        await orkosi.Products.UpdateProductAsync("p1", new JsonObject { ["name"] = "Shop", ["seats"] = 3 });
        var id = JsonNode.Parse("{\"data\":[{\"id\":12}]}")?["data"]?[0]?["id"];
        await orkosi.Tasks.CreateTaskAsync(new { product_id = id, title = "Add a pricing page" });

        Assert.All(handler.Calls, call => Assert.Equal("application/json", call.ContentType));
        Assert.Equal("{\"name\":\"Shop\",\"tags\":[\"a\"]}", handler.Calls[0].Body);
        Assert.Equal("{\"name\":\"Shop\",\"plan\":null}", handler.Calls[1].Body);
        Assert.Equal("{\"name\":\"Shop\",\"seats\":3}", handler.Calls[2].Body);
        Assert.Equal("{\"product_id\":12,\"title\":\"Add a pricing page\"}", handler.Calls[3].Body);
        Assert.Equal("PATCH", handler.Calls[0].Method);
        Assert.Equal("POST", handler.Calls[3].Method);
    }

    [Fact]
    public async Task A_body_the_route_does_not_require_may_be_left_out()
    {
        var handler = new FakeHandler();
        var orkosi = Client(handler);

        await orkosi.Protocols.RunProtocolAsync(3);
        await orkosi.Protocols.RunProtocolAsync(3, new { dry_run = true });

        Assert.Equal($"{Api}/protocols/3/run", handler.Calls[0].Url);
        Assert.Null(handler.Calls[0].Body);
        Assert.Null(handler.Calls[0].ContentType);
        Assert.Equal("{\"dry_run\":true}", handler.Calls[1].Body);

        // A token in the place of the body is a mistake the compiler cannot see; it is refused, not sent.
        using var source = new CancellationTokenSource();
        await Assert.ThrowsAsync<ArgumentException>(() => orkosi.Protocols.RunProtocolAsync(3, source.Token));
        Assert.Equal(2, handler.Calls.Count);
    }

    [Fact]
    public async Task Signup_needs_no_key_and_every_other_call_refuses_to_leave_without_one()
    {
        var saved = Environment.GetEnvironmentVariable("ORKOSI_API_KEY");
        Environment.SetEnvironmentVariable("ORKOSI_API_KEY", null);
        try
        {
            var handler = new FakeHandler(new Answer(201, "{\"data\":{\"api_key\":\"ak_new\"}}"));
            var orkosi = new OrkosiClient(new OrkosiOptions { ApiKey = "", HttpMessageHandler = handler });

            var error = await Assert.ThrowsAsync<OrkosiException>(() => orkosi.Account.MeAsync());
            Assert.Equal("NO_API_KEY", error.Code);
            Assert.Equal(0, error.Status);
            Assert.Empty(handler.Calls);

            var answer = await orkosi.Account.SignupAsync(new { email = "ada@example.com" });
            Assert.Equal("ak_new", answer?["data"]?["api_key"]?.GetValue<string>());
            var signup = Assert.Single(handler.Calls);
            Assert.Equal($"{Api}/signup", signup.Url);
            Assert.Equal("POST", signup.Method);
            Assert.Null(signup.Authorization);

            await orkosi.Meta.HealthAsync();
            await orkosi.RequestAsync("GET", "/tools", null, null, auth: false);
            Assert.All(handler.Calls, call => Assert.Null(call.Authorization));
            Assert.Equal(3, handler.Calls.Count);
        }
        finally
        {
            Environment.SetEnvironmentVariable("ORKOSI_API_KEY", saved);
        }
    }

    [Fact]
    public async Task The_key_and_the_server_default_to_the_environment()
    {
        var savedKey = Environment.GetEnvironmentVariable("ORKOSI_API_KEY");
        Environment.SetEnvironmentVariable("ORKOSI_API_KEY", "ak_from_env");
        Environment.SetEnvironmentVariable("ORKOSI_API_URL", "http://localhost:4000");
        try
        {
            var handler = new FakeHandler();
            await new OrkosiClient(new OrkosiOptions { HttpMessageHandler = handler }).Account.MeAsync();
            await new OrkosiClient(new OrkosiOptions { ApiKey = "ak_own", BaseUrl = "http://127.0.0.1:1", HttpMessageHandler = handler }).Account.MeAsync();

            Assert.Equal("http://localhost:4000/api/v1/public/me", handler.Calls[0].Url);
            Assert.Equal("Bearer ak_from_env", handler.Calls[0].Authorization);
            Assert.Equal("http://127.0.0.1:1/api/v1/public/me", handler.Calls[1].Url);
            Assert.Equal("Bearer ak_own", handler.Calls[1].Authorization);
        }
        finally
        {
            Environment.SetEnvironmentVariable("ORKOSI_API_KEY", savedKey);
            Environment.SetEnvironmentVariable("ORKOSI_API_URL", null);
        }
    }

    [Fact]
    public async Task An_error_answer_becomes_an_exception_with_the_status_the_code_and_the_request_id()
    {
        var handler = new FakeHandler(new Answer(404, "{\"error\":\"Product not found\",\"code\":\"NOT_FOUND\"}")
        {
            Headers = { ["x-request-id"] = "req_1" },
        });

        var error = await Assert.ThrowsAsync<OrkosiException>(() => Client(handler).Products.GetProductAsync(9));

        Assert.Equal(404, error.Status);
        Assert.Equal("NOT_FOUND", error.Code);
        Assert.Equal("req_1", error.RequestId);
        Assert.Equal("{\"error\":\"Product not found\",\"code\":\"NOT_FOUND\"}", Json(error.Body));
        Assert.Equal("GET /products/9: 404 Product not found", error.Message);
        Assert.IsNotType<OrkosiConnectionException>(error);
    }

    [Fact]
    public async Task A_nested_error_and_an_answer_that_is_not_json_are_read_too()
    {
        var nested = new FakeHandler(new Answer(422, "{\"error\":{\"message\":\"Title is required\",\"code\":\"VALIDATION_ERROR\"}}"));
        var first = await Assert.ThrowsAsync<OrkosiException>(() => Client(nested).Tasks.CreateTaskAsync(new { }));
        Assert.Equal(422, first.Status);
        Assert.Equal("VALIDATION_ERROR", first.Code);
        Assert.Equal("POST /tasks: 422 Title is required", first.Message);
        Assert.Null(first.RequestId);

        var page = new FakeHandler(new Answer(500, "<html>Bad gateway</html>"));
        var second = await Assert.ThrowsAsync<OrkosiException>(() => Client(page).Tasks.CreateTaskAsync(new { }));
        Assert.Equal(500, second.Status);
        Assert.Null(second.Code);
        Assert.Equal("<html>Bad gateway</html>", second.Body?.GetValue<string>());
        Assert.StartsWith("POST /tasks: 500 ", second.Message);
    }

    [Fact]
    public async Task A_rate_limit_is_waited_out_and_repeated_for_any_method_up_to_max_retries()
    {
        var limited = new Answer(429, "{\"error\":\"Slow down\",\"code\":\"RATE_LIMITED\"}") { Headers = { ["Retry-After"] = "7" } };

        var first = new FakeHandler(limited, new Answer(201, "{\"data\":{\"id\":1}}"));
        var answer = await Client(first).Tasks.CreateTaskAsync(new { title = "x" });
        Assert.Equal(1, answer?["data"]?["id"]?.GetValue<int>());
        Assert.Equal(2, first.Calls.Count);
        Assert.Equal(new[] { TimeSpan.FromSeconds(7) }, _waits);
        Assert.Equal(first.Calls[0].Body, first.Calls[1].Body);

        _waits.Clear();
        var always = new FakeHandler(limited);
        var error = await Assert.ThrowsAsync<OrkosiException>(
            () => Client(always, o => o.MaxRetries = 1).Tasks.CreateTaskAsync(new { title = "x" }));
        Assert.Equal(429, error.Status);
        Assert.Equal("RATE_LIMITED", error.Code);
        Assert.Equal(2, always.Calls.Count);
        Assert.Single(_waits);
    }

    [Fact]
    public async Task The_wait_doubles_from_half_a_second_and_never_passes_thirty_seconds()
    {
        var plain = new FakeHandler(new Answer(429, "{}"));
        await Assert.ThrowsAsync<OrkosiException>(() => Client(plain, o => o.MaxRetries = 3).Account.MeAsync());
        Assert.Equal(4, plain.Calls.Count);
        Assert.Equal(new[] { TimeSpan.FromSeconds(0.5), TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2) }, _waits);

        _waits.Clear();
        var slow = new FakeHandler(new Answer(429, "{}") { Headers = { ["Retry-After"] = "3600" } }, new Answer());
        await Client(slow).Account.MeAsync();
        Assert.Equal(new[] { TimeSpan.FromSeconds(30) }, _waits);
    }

    [Fact]
    public async Task An_unreachable_gateway_is_repeated_for_a_read_and_never_for_a_write()
    {
        var down = new Answer(503, "upstream down") { Headers = { ["Retry-After"] = "0" } };

        var read = new FakeHandler(down, new Answer(Body: "{\"data\":[]}"));
        var answer = await Client(read).Products.ListProductsAsync();
        Assert.Equal("{\"data\":[]}", Json(answer));
        Assert.Equal(2, read.Calls.Count);
        Assert.Equal(new[] { TimeSpan.Zero }, _waits);

        _waits.Clear();
        var write = new FakeHandler(down);
        var error = await Assert.ThrowsAsync<OrkosiException>(
            () => Client(write).Products.CreateProductAsync(new { name = "x" }));
        Assert.Equal(503, error.Status);
        Assert.Equal("upstream down", error.Body?.GetValue<string>());
        Assert.Single(write.Calls);
        Assert.Empty(_waits);

        var never = new FakeHandler(down);
        await Assert.ThrowsAsync<OrkosiException>(() => Client(never, o => o.MaxRetries = 0).Products.ListProductsAsync());
        Assert.Single(never.Calls);
    }

    [Fact]
    public async Task A_network_failure_is_a_connection_error_raised_once_for_a_write_and_repeated_for_a_read()
    {
        var failure = new HttpRequestException("Connection refused");

        var write = new FakeHandler(failure);
        var error = await Assert.ThrowsAsync<OrkosiConnectionException>(
            () => Client(write).Tasks.CreateTaskAsync(new { title = "x" }));
        Assert.IsAssignableFrom<OrkosiException>(error);
        Assert.Equal(0, error.Status);
        Assert.Equal("CONNECTION_ERROR", error.Code);
        Assert.Equal("POST /tasks: Connection refused", error.Message);
        Assert.Same(failure, error.InnerException);
        Assert.Single(write.Calls);

        var read = new FakeHandler(failure, failure, new Answer(Body: "{\"data\":{\"ok\":true}}"));
        var answer = await Client(read).Account.MeAsync();
        Assert.Equal("{\"data\":{\"ok\":true}}", Json(answer));
        Assert.Equal(3, read.Calls.Count);

        var gone = new FakeHandler(failure);
        await Assert.ThrowsAsync<OrkosiConnectionException>(() => Client(gone).Account.MeAsync());
        Assert.Equal(3, gone.Calls.Count);
    }

    [Fact]
    public async Task An_attempt_past_its_timeout_is_a_connection_error_and_a_cancelled_call_stays_cancelled()
    {
        var silent = new FakeHandler(new Answer { Hang = true });
        var orkosi = Client(silent, o => o.Timeout = TimeSpan.FromMilliseconds(50));

        var error = await Assert.ThrowsAsync<OrkosiConnectionException>(() => orkosi.Tasks.CreateTaskAsync(new { title = "x" }));
        Assert.Equal(0, error.Status);
        Assert.Equal("POST /tasks: no answer within 50 ms", error.Message);
        Assert.Single(silent.Calls);

        using var source = new CancellationTokenSource();
        source.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => orkosi.Account.MeAsync(source.Token));
    }

    [Fact]
    public async Task The_server_address_is_an_option_with_or_without_the_api_prefix()
    {
        var handler = new FakeHandler();

        var origin = Client(handler, o => o.BaseUrl = "http://localhost:3000/");
        await origin.Meta.HealthAsync();
        var prefixed = Client(handler, o => o.BaseUrl = "http://localhost:3000/api/v1/public");
        await prefixed.RequestAsync("get", "me");
        await prefixed.RequestAsync("GET", "/products", new Dictionary<string, object?> { ["limit"] = 1 });

        Assert.Equal("http://localhost:3000/api/v1/public", origin.BaseUrl);
        Assert.Equal("http://localhost:3000/api/v1/public", prefixed.BaseUrl);
        Assert.Equal("http://localhost:3000/api/v1/public/health", handler.Calls[0].Url);
        Assert.Equal("http://localhost:3000/api/v1/public/me", handler.Calls[1].Url);
        Assert.Equal("GET", handler.Calls[1].Method);
        Assert.Equal("http://localhost:3000/api/v1/public/products?limit=1", handler.Calls[2].Url);
        Assert.Equal(Api, new OrkosiClient("ak_test").BaseUrl);
    }

    [Fact]
    public async Task An_empty_answer_is_null()
    {
        Assert.Null(await Client(new FakeHandler(new Answer(204))).Products.ArchiveProductAsync(1));
        Assert.Null(await Client(new FakeHandler(new Answer(200, ""))).Meta.HealthAsync());
        Assert.Null(await Client(new FakeHandler(new Answer(200, "ok"))).Meta.HealthAsync());
    }

    [Fact]
    public async Task A_passed_in_http_client_is_used_and_left_open()
    {
        var handler = new FakeHandler();
        using var http = new HttpClient(handler);

        using (var orkosi = new OrkosiClient(new OrkosiOptions { ApiKey = "ak_test", HttpClient = http }))
        {
            await orkosi.Account.MeAsync();
        }

        await http.GetAsync("http://localhost/after");
        Assert.Equal(2, handler.Calls.Count);
    }

    [Fact]
    public void Every_area_of_the_api_is_on_the_client_and_the_package_carries_the_library_version()
    {
        using var orkosi = Client(new FakeHandler());
        Assert.NotNull(orkosi.Account);
        Assert.NotNull(orkosi.Products);
        Assert.NotNull(orkosi.Tasks);
        Assert.NotNull(orkosi.Social);
        Assert.NotNull(orkosi.Ads);
        Assert.NotNull(orkosi.Billing);
        Assert.NotNull(orkosi.Tools);
        Assert.NotNull(orkosi.Bookings);
        Assert.Same(orkosi.Social, orkosi.Social);
        Assert.NotNull(typeof(SocialResource).GetMethod("CreateSocialPostAsync"));

        var areas = typeof(OrkosiClient).GetProperties().Where(p => p.PropertyType.Name.EndsWith("Resource")).ToList();
        Assert.True(areas.Count >= 17, $"{areas.Count} areas");
        Assert.All(areas, area => Assert.NotNull(area.GetValue(orkosi)));

        var packed = typeof(OrkosiClient).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
        Assert.Equal(OrkosiVersion.Version, packed?.InformationalVersion.Split('+')[0]);
        Assert.Matches(@"^\d+\.\d+\.\d+$", OrkosiVersion.ApiVersion);
    }
}
