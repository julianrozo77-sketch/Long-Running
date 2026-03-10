# Long-Running Job Processor

A production-ready SPA that simulates heavy long-running background processing with real-time character-by-character streaming, built with .NET 9, React, SignalR, and Docker.

## Prerequisites

- .NET 9 SDK
- Node.js 22+
- Docker & Docker Compose (for containerized mode)

## Quick Start (Docker)

```bash
# Generate the Basic Auth credentials file (only needed once)
cd docker/nginx
# Option A: Using htpasswd (if available)
htpasswd -cb .htpasswd user password
# Option B: Using Docker (works on any system)
docker run --rm httpd:alpine htpasswd -nb user password > .htpasswd

# Start all containers
cd ..
docker-compose up --build
```

Then open [http://localhost:8080](http://localhost:8080)

**Credentials:** `user` / `password`

## Development Mode (without Docker)

Run backend and frontend in two separate terminals:

**Terminal 1 — Backend API:**
```bash
dotnet run --project src/LongRunningJob.API --urls "http://localhost:63651"
```

**Terminal 2 — Frontend (Vite dev server):**
```bash
cd src/LongRunningJob.Web
npm install
npm run dev
```

Then open [http://localhost:5173](http://localhost:5173)

The Vite dev server proxies `/hubs/*` and `/health` to the backend automatically. No authentication is required in development mode.

## Architecture Overview

```
┌─────────────────────────────────────────────────────────────┐
│                   NGINX (Container 1)                        │
│          Basic Auth + Reverse Proxy + WS Upgrade             │
└─────────────┬──────────────────────────────────┬────────────┘
              │ /hubs/*                          │ /*
              ▼                                  ▼
┌─────────────────────────────┐   ┌──────────────────────────┐
│    API Container (2)         │   │  Web Container (3)       │
│                              │   │  nginx:alpine            │
│  ProcessingHub (orchestrate) │   │  React SPA static files  │
│       ↓ enqueue              │   └──────────────────────────┘
│  Channel<JobRequest>         │
│       ↓ consume              │
│  JobProcessingWorker         │
│  (BackgroundService)         │
│       ↓ emit via             │
│  IHubContext<ProcessingHub>  │
└──────────────────────────────┘
```

## Design Decisions

### Why SignalR over Server-Sent Events (SSE)?

SignalR provides bidirectional communication natively — the client needs to invoke `StartProcessing` and `CancelProcessing` on the server. With SSE (unidirectional, server→client only), start and cancel would require separate REST endpoints, creating two communication channels instead of one. SignalR also provides automatic reconnection with configurable retry policies via `withAutomaticReconnect`, typed Hub contracts that mirror frontend types (`hubContracts.ts`), and built-in connection lifecycle events (`onreconnecting`, `onreconnected`, `onclose`). SSE would require manual implementation of all of these.

### Why BackgroundService + IHubContext instead of processing in the Hub?

The Hub is a connection handler — its methods should return quickly. If processing runs inside the Hub method, each multi-hour job occupies a thread from the connection handler pool. With 200 concurrent users, the Hub stops accepting new connections. By decoupling to a `BackgroundService` with `Channel<T>` as the communication mechanism, the Hub method returns immediately after enqueuing, and the Worker processes jobs in parallel with `SemaphoreSlim` concurrency control. The Hub stays free to receive Cancel requests and handle disconnections.

### Why Channel\<T\> for job queuing?

Built-in producer-consumer pattern in .NET with async support and backpressure. The Channel is bounded (configurable capacity) to prevent unbounded memory growth. Lighter than an external message queue. Migration path: replace with RabbitMQ or Redis Streams for distributed scenarios.

### Why not IAsyncEnumerable streaming in the Hub?

Considered it — it's elegant and cancellation comes free. But it requires processing inside the Hub method (long-lived thread). The trade-off: more plumbing code with BackgroundService, but the architecture scales for heavy, multi-hour jobs as the requirements specify.

### Configuration via IOptions\<ProcessingOptions\>

All magic numbers are externalized to `appsettings.json`: max input length, delay range, max concurrent jobs, emit timeout, channel capacity. Configurable without recompilation.

### In-memory state (conscious trade-off)

Job state lives in `ConcurrentDictionary`. For production with multi-hour jobs, this would be backed by Redis with checkpoint/resume capability. Current scope prioritizes demonstrating correct architecture patterns over persistence infrastructure.

### Scaling Considerations

This implementation uses in-memory state and SignalR without a backplane. This works correctly with a single instance or with sticky sessions on a load balancer.

For horizontal scaling without sticky sessions:
1. **SignalR Redis Backplane** — allows any instance to emit to any connection
2. **Redis-backed job state** — `JobContext` serialized to Redis, cancellation via polled flag
3. **Shared queue** — RabbitMQ or Redis Streams replacing the in-memory Channel

The current architecture makes this migration straightforward: `IJobOrchestrator` is an interface, so swapping `ConcurrentDictionary` for Redis requires only a new implementation without changing the Worker or Hub.

### What I chose NOT to include (and why)

| Library/Pattern | Why not |
|---|---|
| FluentValidation | One input field with 2 rules doesn't justify the dependency |
| MediatR | One use case doesn't justify CQRS/Mediator overhead |
| Polly | No external HTTP calls to retry. SignalR disconnects are handled by `OnDisconnectedAsync` |
| Entity Framework | No persistence required by the spec |
| Swagger/OpenAPI | 95% of communication is SignalR, not REST |

## Known Limitations

**Character counting operates at UTF-16 code unit level.** C#'s `char` type represents a UTF-16 code unit, not a Unicode grapheme cluster. Composite emoji like 👨‍👩‍👧‍👦 (7 code units) are counted as individual surrogate pairs and ZWJ characters. For grapheme-aware processing, `StringInfo.GetTextElementEnumerator()` would be needed — a trade-off documented here as the spec uses ASCII examples.

**Job state is volatile.** If the container restarts, active jobs are lost. Users receive a cancellation notification (30s grace period) or see a disconnection in the UI with their partial result preserved.

**Per-connection isolation, not per-user.** Basic Auth doesn't provide per-tab identity. Two browser tabs = two connections = two independent jobs. For per-user isolation, JWT/OAuth2 with session claims would be needed.

## Usage

1. Enter any text in the input field (up to 10,000 characters)
2. Click **Process** (or press Enter)
3. Watch the result stream character-by-character in real time with a progress bar
4. Optionally click **Cancel** to stop mid-processing — partial results are preserved
5. Click **New Processing** to start over

The processor counts character frequencies (sorted by ordinal value), appends a `/` separator, then the Base64 encoding of the original input. Example: `"Hello, World!"` → `" 1!1,1H1W1d1e1l3o2r1/SGVsbG8sIFdvcmxkIQ=="`

## Project Structure

```
LongRunningJob/
├── docker/
│   ├── docker-compose.yml
│   └── nginx/
│       ├── nginx.conf
│       └── .htpasswd              # Generated — not committed
├── src/
│   ├── LongRunningJob.Core/       # Domain models, interfaces, services
│   ├── LongRunningJob.Infrastructure/  # Job orchestration, background worker
│   ├── LongRunningJob.API/        # SignalR hub, notifications, middleware
│   └── LongRunningJob.Web/        # React SPA (Vite + TypeScript)
└── tests/
    ├── LongRunningJob.UnitTests/  # xUnit + NSubstitute
    └── smoke-test.sh              # Integration smoke test (requires Docker)
```

## Running Tests

All commands run from the repository root:

```bash
# Backend unit tests (42 tests)
dotnet test

# Frontend tests (39 tests)
cd src/LongRunningJob.Web
npm install   # if not already done
npm test

# Smoke test (requires running Docker containers)
bash tests/smoke-test.sh
```

## Tech Stack

- .NET 9 / C# 13
- React 19 / TypeScript / Vite
- SignalR (WebSockets)
- Docker / Docker Compose / Nginx
- Basic Auth via Nginx
- xUnit / NSubstitute
- Vitest / React Testing Library
- Serilog (structured logging)
- Bootstrap 5
