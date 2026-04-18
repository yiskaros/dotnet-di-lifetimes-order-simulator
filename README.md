# Order processing — DI lifetimes and concurrency

**TL;DR:** This project demonstrates correct and incorrect use of DI lifetimes under concurrent load.

## Overview

This repository is a small **.NET 8** solution that simulates order processing through a Web API. It is built to study **dependency injection lifetimes**, **request-scoped state**, **safe aggregation of statistics under concurrency**, and an optional **bug demonstration** when a request-bound service is registered with the wrong lifetime.

The solution contains:

- **`OrderProcessing.Api`** — ASP.NET Core Web API with Swagger, order processing endpoint, and application-wide statistics.
- **`OrderProcessing.Demo`** — Console client that fires many parallel HTTP requests against the API and prints whether per-request data stayed isolated.

---

## Architecture

```text
┌─────────────────────────────────────────────────────────────────┐
│                        OrdersController                         │
│  POST /api/orders/process    GET /api/orders/stats              │
└───────────────┬───────────────────────────────┬─────────────────┘
                │                               │
                ▼                               ▼
        ┌────────────────┐              ┌────────────────────┐
        │ IOrderProcessor│              │IStatisticsCollector│
        │   (scoped)     │              │   (singleton)      │
        └───────┬────────┘              └─────────┬──────────┘
                │                                 │
                │         ┌───────────────────────┘
                │         │
                ▼         ▼
        ┌────────────────────────────────────┐
        │ IRequestContext  IRandomGenerator  │
        │ (scoped*, or      (singleton)      │
        │  singleton in                      │
        │  bug demo)                         │
        └────────────────────────────────────┘
```

- **HTTP layer** — `OrdersController` validates input and delegates to `IOrderProcessor` for processing and `IStatisticsCollector` for aggregated metrics.
- **Processing pipeline** — `OrderProcessor` applies a random delay (simulated work), records duration in the statistics collector, and builds a response using per-request context (correlation ID, start time, user agent).
- **Request context** — `RequestContext` captures values when constructed (correlation ID, UTC start time, user agent from `IHttpContextAccessor`). It must align with **one logical HTTP request** when registered correctly.
- **Demo client** — Uses `Parallel.ForEachAsync` with a configurable degree of parallelism to stress the API and detect **duplicate correlation IDs** when isolation breaks.

\* *By default `IRequestContext` is scoped; see [Bug demonstration](#bug-demonstration).*

---

## Lifetime decisions

| Registration | Implementation | Lifetime | Rationale |
|--------------|----------------|----------|-----------|
| `IOrderProcessor` | `OrderProcessor` | **Scoped** | One processor instance per request; aligns with request-scoped dependencies it consumes. |
| `IRequestContext` | `RequestContext` | **Scoped** (default) | Holds **per-request** identifiers and metadata. A new instance per HTTP request is required so concurrent requests do not share state. |
| `IStatisticsCollector` | `StatisticsCollector` | **Singleton** | Global counters and rolling window of last durations must reflect **all** requests across the process. Implementation uses locking for thread-safe updates. |
| `IRandomGenerator` | `RandomGenerator` | **Singleton** | Stateless wrapper around `Random.Shared` (thread-safe). Singleton avoids unnecessary allocations; behavior does not depend on request identity. |

**Scoped capturing singletons** — `OrderProcessor` (scoped) depends on `IStatisticsCollector` (singleton). That is valid: singletons may be injected into scoped services. The problematic direction is when a singleton depends on a scoped service, which can lead to shared request state. The optional bug mode approximates this for `IRequestContext`.

---

## Concurrency handling

- **API** — ASP.NET Core processes requests concurrently; multiple threads may call `IOrderProcessor` and `IStatisticsCollector` at the same time.
- **`StatisticsCollector`** — All mutations of shared fields (`_totalOrdersProcessed`, `_totalDurationMilliseconds`, `_lastFiveDurations`) happen under a **single lock** (`lock (_sync)`), so recorded totals and the “last five durations” queue stay consistent.
- **`RandomGenerator`** — Uses `Random.Shared`, which is safe for concurrent use.
- **Demo** — Uses `Parallel.ForEachAsync` with `MaxDegreeOfParallelism` to control how many in-flight HTTP calls run at once, and `ConcurrentBag` for thread-safe collection of results and failures.

---

## Bug demonstration

This demonstrates a real-world misconfiguration where request-scoped data is accidentally shared across requests.

`RequestContext` is **designed** to be created once per request: its constructor sets `CorrelationId`, `StartTimeUtc`, and reads the current `HttpContext` for the user agent.

If `IRequestContext` is registered as **Singleton** while `IOrderProcessor` remains **Scoped**, the same `RequestContext` instance is reused across all requests. Under concurrency, responses can show **duplicate correlation IDs** and **inconsistent** pairing of metadata—exactly what the demo client reports in the “Request isolation” line.

**Enable the bug**

1. **Configuration** — In `appsettings.json`, set `BugDemo:UseWrongRequestContextLifetime` to `true`, **or**
2. **Environment variable** — `BugDemo__UseWrongRequestContextLifetime=true`, **or**
3. **Launch profile** — Run the API with the **`http-bugdemo`** profile (see `Properties/launchSettings.json`), which sets that environment variable.

**Correct behavior** — Leave the flag `false` (default) or use the normal `http` / `https` profiles so `IRequestContext` stays **Scoped**.

---

## How to run API

From the repository root:

```bash
dotnet run --project src/OrderProcessing.Api/OrderProcessing.Api.csproj
```

- Default HTTP URL (project profile `http`): **http://localhost:5267**
- HTTPS (profile `https`): **https://localhost:7138** (and HTTP on 5267)
- Swagger UI (Development): **/swagger**

To run with the bug demonstration enabled:

```bash
$env:BugDemo__UseWrongRequestContextLifetime="true"   # PowerShell
dotnet run --project src/OrderProcessing.Api/OrderProcessing.Api.csproj
```

Or select launch profile **`http-bugdemo`** from your IDE.

---

## How to run demo

1. Start the API (see above), with or without the bug flag.
2. In another terminal, from the repository root:

```bash
dotnet run --project src/OrderProcessing.Demo/OrderProcessing.Demo.csproj
```

**Arguments** (optional):

```text
dotnet run --project src/OrderProcessing.Demo/OrderProcessing.Demo.csproj -- [baseUrl] [totalRequests] [maxParallelism]
```

| Argument | Default | Description |
|----------|---------|-------------|
| `baseUrl` | `http://localhost:5267` | API root URL |
| `totalRequests` | `40` | Number of POST `/api/orders/process` calls |
| `maxParallelism` | `12` | `Parallel.ForEachAsync` max degree of parallelism |

Example:

```bash
dotnet run --project src/OrderProcessing.Demo/OrderProcessing.Demo.csproj -- http://localhost:5267 100 20
```

The demo prints a **Requests Summary** (including duplicate correlation ID detection) and then **GET /api/orders/stats** output.

### Expected behavior

- **With correct configuration:**
  - All correlation IDs are unique
  - No request state is shared

- **With bug enabled:**
  - Duplicate correlation IDs may appear
  - Request-specific data is shared across requests

---

## Answers to assignment questions

1. **Why is `RequestContext` not Singleton?**  
   It stores **per-request** data (correlation ID, start time, user agent) captured when the instance is created. A singleton would reuse one instance for every concurrent HTTP request, so responses would share and overwrite that state—exactly what the optional bug demo shows (duplicate correlation IDs, broken isolation).

2. **When is Singleton dangerous?**  
   When the type holds **mutable or request-scoped** state, or when a longer-lived service (singleton) **captures** a shorter-lived dependency incorrectly. Here, singleton `IRequestContext` lets all requests share one context unless the implementation is fully stateless and thread-safe by design.

3. **When is Transient wasteful?**  
   When the service is **cheap to construct but resolved very often** (e.g. many times per request or in a tight loop) and has no per-resolution identity requirement—creating a new instance every time adds allocation and GC pressure without benefit. Prefer singleton for truly stateless, thread-safe types, or scoped when one instance per request is enough.

4. **What bug surprised you most?**  
   The most surprising bug was that when I used Singleton for `IRequestContext`, the system didn’t crash or show errors.
   Everything looked like it was working, but under parallel requests, data like the correlation ID was shared between different requests.
   This showed me that a wrong DI lifetime can break the logic of the system without any obvious errors, making it harder to detect.

---

## Repository layout

```text
OrderProcessing.sln
src/
  OrderProcessing.Api/       # Web API, DI registration, services, controllers
  OrderProcessing.Demo/      # Console load / verification client
```
