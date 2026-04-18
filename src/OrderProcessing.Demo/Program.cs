    using System.Collections.Concurrent;
    using System.Net;
    using System.Net.Http.Json;
    using OrderProcessing.Demo.Models;

    var baseUrl = args.Length > 0 ? args[0].TrimEnd('/') : "http://localhost:5267";
    var totalRequests = args.Length > 1 && int.TryParse(args[1], out var parsedCount) ? parsedCount : 40;
    var maxParallelism = args.Length > 2 && int.TryParse(args[2], out var parsedParallelism) ? parsedParallelism : 12;

    if (!ValidateRunParameters(totalRequests, maxParallelism)) return;

    PrintRunParameters(baseUrl, totalRequests, maxParallelism);

    using var httpClient = CreateConfiguredClient(baseUrl);

    var (responses, failures) = await SendProcessRequestsAsync(httpClient, totalRequests, maxParallelism);
    PrintRequestSummary(totalRequests, responses, failures);
    PrintFailureDetails(failures);

    await FetchAndPrintStatsAsync(httpClient);

    static bool ValidateRunParameters(int totalRequests, int maxParallelism)
    {
        if (totalRequests <= 0)
        {
            Console.WriteLine($"Invalid totalRequests value '{totalRequests}'. It must be greater than 0.");
            return false;
        }

        if (maxParallelism <= 0)
        {
            Console.WriteLine($"Invalid maxParallelism value '{maxParallelism}'. It must be greater than 0.");
            return false;
        }

        return true;
    }

    static HttpClient CreateConfiguredClient(string baseUrl)
    {
        var client = new HttpClient
        {
            BaseAddress = new Uri(baseUrl),
            Timeout = TimeSpan.FromSeconds(30)
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("order-processing-demo");
        return client;
    }

    static void PrintRunParameters(string baseUrl, int totalRequests, int maxParallelism)
    {
        Console.WriteLine($"API Base URL: {baseUrl}");
        Console.WriteLine($"Total Requests: {totalRequests}");
        Console.WriteLine($"Max Parallelism: {maxParallelism}");
        Console.WriteLine("Sending parallel POST /api/orders/process requests...");
    }

    static async Task<(List<ProcessOrderResponse> Responses, ConcurrentBag<(int Index, string Message)> Failures)> SendProcessRequestsAsync(
        HttpClient httpClient,
        int totalRequests,
        int maxParallelism)
    {
        var successfulResponses = new ConcurrentBag<ProcessOrderResponse>();
        var failures = new ConcurrentBag<(int Index, string Message)>();

        await Parallel.ForEachAsync(
            Enumerable.Range(1, totalRequests),
            new ParallelOptions { MaxDegreeOfParallelism = maxParallelism },
            async (index, cancellationToken) =>
            {
                try
                {
                    var request = new ProcessOrderRequest
                    {
                        OrderReference = $"ORDER-{index:D4}"
                    };

                    using var response = await httpClient.PostAsJsonAsync("/api/orders/process", request, cancellationToken);
                    if (!response.IsSuccessStatusCode)
                    {
                        failures.Add((index, $"Request {index} failed with status {(int)response.StatusCode} ({response.ReasonPhrase ?? "Unknown reason"})."));
                        return;
                    }

                    var payload = await response.Content.ReadFromJsonAsync<ProcessOrderResponse>(cancellationToken: cancellationToken);
                    if (payload is null)
                    {
                        failures.Add((index, $"Request {index} returned an empty success payload."));
                        return;
                    }

                    successfulResponses.Add(payload);
                }
                catch (Exception ex)
                {
                    failures.Add((index, $"Request {index} failed: {ex.Message}"));
                }
            });

        return (successfulResponses.ToList(), failures);
    }

    static void PrintRequestSummary(
        int totalRequests,
        IReadOnlyCollection<ProcessOrderResponse> responses,
        IReadOnlyCollection<(int Index, string Message)> failures)
    {
        Console.WriteLine();

        var successfulResponseCount = responses.Count;
        var distinctCorrelationIds = responses
            .Select(item => item.CorrelationId)
            .Distinct()
            .Count();
        var distinctStartTimes = responses
            .Select(item => item.StartTimeUtc)
            .Distinct()
            .Count();
        var distinctUserAgents = responses
            .Select(item => item.UserAgent)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();
        var duplicateCorrelationIds = successfulResponseCount - distinctCorrelationIds;
        var duplicateStartTimes = successfulResponseCount - distinctStartTimes;
        var requestIsolationStatus = duplicateCorrelationIds == 0
            ? "OK (all correlation IDs are unique)"
            : $"ERROR ({Math.Max(0, duplicateCorrelationIds)} duplicate correlation IDs found)";

        Console.WriteLine("Requests Summary");
        Console.WriteLine($"- Total requests sent: {totalRequests}");
        Console.WriteLine($"- Successful responses: {successfulResponseCount}");
        Console.WriteLine($"- Failed requests: {failures.Count}");
        Console.WriteLine($"- Distinct correlation IDs: {distinctCorrelationIds}");
        Console.WriteLine($"- Duplicate correlation IDs: {Math.Max(0, duplicateCorrelationIds)}");
        Console.WriteLine($"- Distinct start times: {distinctStartTimes}");
        Console.WriteLine($"- Duplicate start times: {Math.Max(0, duplicateStartTimes)} (non-critical)");
        Console.WriteLine($"- Distinct user agents: {distinctUserAgents}");
        Console.WriteLine($"- Request isolation: {requestIsolationStatus}");
    }

    static void PrintFailureDetails(IReadOnlyCollection<(int Index, string Message)> failures)
    {
        if (failures.Count == 0)
        {
            return;
        }

        Console.WriteLine();
        Console.WriteLine("Failure details:");
        foreach (var failure in failures
            .OrderBy(item => item.Index)
            .Take(5))
        {
            Console.WriteLine($"- {failure.Message}");
        }
    }

    static async Task FetchAndPrintStatsAsync(HttpClient httpClient)
    {
        Console.WriteLine();
        Console.WriteLine("Fetching GET /api/orders/stats...");

        try
        {
            using var statsResponse = await httpClient.GetAsync("/api/orders/stats");
            if (!statsResponse.IsSuccessStatusCode)
            {
                Console.WriteLine($"Stats request failed with status {(int)statsResponse.StatusCode} ({statsResponse.ReasonPhrase ?? "Unknown reason"}).");
                return;
            }

            var stats = await statsResponse.Content.ReadFromJsonAsync<OrderStatsResponse>();
            if (stats is null)
            {
                Console.WriteLine("Stats response was empty.");
                return;
            }

            Console.WriteLine("Statistics Summary");
            Console.WriteLine($"- Total orders processed: {stats.TotalOrdersProcessed}");
            Console.WriteLine($"- Average processing time (ms): {stats.AverageProcessingTimeMilliseconds:F2}");
            Console.WriteLine($"- Last 5 durations (ms): [{string.Join(", ", stats.LastFiveProcessingDurationsMilliseconds)}]");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Stats request failed: {ex.Message}");
        }
    }