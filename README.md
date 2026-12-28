# Clean Architecture Orders Starter (.NET 8)

[![.NET CI](https://github.com/Karthik-Projects-Works/dotnet-clean-orders-starter/actions/workflows/ci.yml/badge.svg)](https://github.com/Karthik-Projects-Works/dotnet-clean-orders-starter/actions/workflows/ci.yml)
[![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

A compact **ASP.NET Core 8 Minimal API** demonstrating **Clean Architecture**, **idempotent `POST` handling** (`Idempotency-Key` header), the **Transactional Outbox pattern** with a `BackgroundService` dispatcher, RFC 7807 **`ProblemDetails`**, **Health Checks**, **Swagger/OpenAPI**, **xUnit + `WebApplicationFactory` tests**, and a multi-stage **Docker** build.

> Original open-source reference repository by **Karthik T** ([karthik-dotnet.vercel.app](https://karthik-dotnet.vercel.app) · [LinkedIn](https://www.linkedin.com/in/karthik-t-82b8b492/)).

## Architecture

```mermaid
flowchart LR
    C["Client<br/>Idempotency-Key"] --> API["Orders.Api<br/>Minimal API · ProblemDetails"]
    API --> APP["Orders.Application<br/>OrderService · Contracts"]
    APP --> DOM["Orders.Domain<br/>Order · OutboxMessage"]
    INFRA["Orders.Infrastructure<br/>Atomic Store · OutboxDispatcher"] --> APP
    INFRA --> DOM
```

## Key Patterns Demonstrated
- **Idempotency Keys:** Replaying `POST /api/orders` with the same `Idempotency-Key` returns `200 OK` with the original order and does **not** emit a duplicate outbox event.
- **Transactional Outbox:** Orders and `order.created.v1` outbox messages commit atomically in `TryAddWithOutbox(...)`, then `OutboxDispatcherService` asynchronously marks pending messages as dispatched. Swap the in-memory store for EF Core + SQL Server/PostgreSQL and a message broker (RabbitMQ/Service Bus/Kafka) in production.
- **ProblemDetails & Health Checks:** Standard RFC 7807 errors for validation failures and `GET /health` readiness endpoint.

## Run Locally & Test

```bash
dotnet test tests/Orders.Tests/Orders.Tests.csproj
dotnet run --project src/Orders.Api
```

## Run with Docker

```bash
docker build -t orders-starter-api .
docker run -p 8080:8080 orders-starter-api
```

## License
MIT © [Karthik T](https://github.com/Karthik-Projects-Works)
