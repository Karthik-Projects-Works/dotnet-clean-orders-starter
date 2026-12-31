# Clean Architecture Orders Starter (.NET 10)

[![.NET CI](https://github.com/Karthik-Projects-Works/dotnet-clean-orders-starter/actions/workflows/ci.yml/badge.svg)](https://github.com/Karthik-Projects-Works/dotnet-clean-orders-starter/actions/workflows/ci.yml)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

A compact **ASP.NET Core 10 Minimal API** demonstrating **Clean Architecture**, **idempotent `POST` handling** (`Idempotency-Key` header), the **Transactional Outbox pattern** with a `BackgroundService` dispatcher, RFC 7807 **`ProblemDetails`**, **Health Checks**, **Swagger/OpenAPI**, **xUnit + `WebApplicationFactory` tests**, and a multi-stage **Docker** build.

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

Requirements: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0); Docker is optional.

```bash
dotnet test tests/Orders.Tests/Orders.Tests.csproj
dotnet run --project src/Orders.Api -- --urls http://localhost:8080
```

The Swagger UI is at <http://localhost:8080/swagger> and the health endpoint is at <http://localhost:8080/health>.

## Run with Docker

```bash
docker build -t orders-starter-api .
docker run -p 8080:8080 orders-starter-api
```

## Scope and limitations

This is an educational reference implementation. Its in-memory store loses data on restart; the dispatcher logs events rather than publishing to a message broker. Authentication and authorization are not implemented for this demo. Do not expose it as a production service or use real customer data.

See [CONTRIBUTING.md](CONTRIBUTING.md) for how to propose changes and [SECURITY.md](SECURITY.md) for reporting vulnerabilities.

## License
MIT © [Karthik T](https://github.com/Karthik-Projects-Works)
