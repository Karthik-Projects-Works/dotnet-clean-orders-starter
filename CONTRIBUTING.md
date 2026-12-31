# Contributing

Thanks for improving this reference project. Keep proposed changes small, focused, and independently reviewable.

## Getting started

1. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).
2. Fork or clone this repository and create a branch for your change.
3. Run the test suite:

```bash
dotnet restore tests/Orders.Tests/Orders.Tests.csproj
dotnet test tests/Orders.Tests/Orders.Tests.csproj --configuration Release
```

If you have Docker installed, also run:

```bash
docker build -t orders-starter-api .
docker run --rm -p 8080:8080 orders-starter-api
```

Open <http://localhost:8080/health> and <http://localhost:8080/swagger>.

## Pull requests

- Describe why the change is needed and any behavior changes.
- Preserve the existing Clean Architecture dependency boundaries.
- Add or update tests for behavioral changes, and keep the README accurate.
- Do not commit credentials, proprietary code, production data, or generated build outputs.
- Confirm relevant build and test results in the pull request.

Report vulnerabilities as described in [SECURITY.md](SECURITY.md), rather than creating a public issue.
