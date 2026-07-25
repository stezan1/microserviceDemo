# Microservice

A distributed e-commerce microservice platform built on **.NET 10.0**, orchestrated with **.NET Aspire**, demonstrating service-to-service communication, resilience, observability, and clean architecture patterns.

## Architecture Overview

```
                        ┌─────────────────────────────────────┐
                        │      microservice.AppHost (Aspire)  │
                        │   Orchestration / Service Discovery  │
                        └──────────────┬──────────────────────┘
                                       │
                   ┌───────────────────┼───────────────────┐
                   │                   │                   │
         ┌─────────▼─────────┐ ┌───────▼────────┐ ┌───────▼────────┐
         │  ProductService   │ │  OrderService  │ │   ApiGateway   │
         │  Port: 7110/5129  │ │ Port:7015/5168 │ │   (YARP)       │
         │  Database: ProductDb│ │ Database: OrderDb│                │
         └───────────────────┘ └───────┬────────┘ └────────────────┘
                                      │
                              HTTP Client Call
                              (Service Discovery)
                                      │
                                      ▼
                          ┌───────────────────────┐
                          │   ProductService API  │
                          │  /api/products/...    │
                          └───────────────────────┘
```

## Solution Structure

| Project | Path | Purpose |
|---|---|---|
| **microservice.AppHost** | `microservice.AppHost/` | Aspire orchestration host that discovers and runs all services |
| **microservice.ServiceDefaults** | `microservice.ServiceDefaults/` | Shared Aspire defaults: OpenTelemetry, health checks, service discovery, resilience |
| **ProductService** | `Services/ProductService/` | Manages product catalog, pricing, and inventory stock |
| **OrderService** | `Services/OrderService/` | Handles order creation with distributed transaction semantics via stock reduction |
| **ApiGateway** | `Services/ApiGateway/` | Reverse proxy (YARP) for routing external traffic to internal services |
| **IdentityService** | `IdentityService/` | Authentication and identity management (ASP.NET Core Identity + EF Core) |
| **BuildingBlocks** | `BuildingBlocks/` | Shared libraries and cross-cutting concerns |
| **Contracts** | `Services/Contracts/` | Shared DTOs and service contracts between microservices |

## Technology Stack

| Category | Technology |
|---|---|
| **Runtime** | .NET 10.0 |
| **Orchestration** | .NET Aspire 13.2.4 |
| **API Framework** | ASP.NET Core Web API |
| **API Documentation** | OpenAPI 3.0 / Swagger UI |
| **ORM** | Entity Framework Core 10.0 |
| **Database** | SQL Server (`CKS-PC`) |
| **Service Discovery** | Microsoft.Extensions.ServiceDiscovery |
| **Resilience** | Polly (via `AddStandardResilienceHandler`) |
| **Observability** | OpenTelemetry (OTLP exporter, metrics, tracing) |
| **Reverse Proxy** | YARP (Yet Another Reverse Proxy) |
| **Authentication** | ASP.NET Core Identity + JWT Bearer |

## Design Principles

### 1. Microservice per Business Capability
Each service owns its domain and data:
- **ProductService** owns the `Product` aggregate and `ProductDb`
- **OrderService** owns the `Order` aggregate and `OrderDb`
- No direct database sharing between services

### 2. Inter-Service Communication via HTTP + Service Discovery
Services communicate over HTTP using **typed HttpClient** with Aspire service discovery.

```csharp
// OrderService resolves ProductService by logical name
builder.Services.AddHttpClient<ProductClient>(client =>
{
    client.BaseAddress = new Uri("https+http://productservice");
});
```

The `https+http://` scheme tells Aspire to resolve the `productservice` endpoint dynamically, preferring HTTPS when available and falling back to HTTP.

### 3. Distributed Transaction via Compensating Actions
Order creation is a distributed operation spanning two services:
1. Validate product exists (call ProductService)
2. Reduce stock (call ProductService)
3. Create order record (local OrderService DB)

On failure, a **catch block restores stock** to maintain consistency:

```csharp
try
{
    var product = await _productClient.GetProductByIdAsync(request.ProductId);
    var stockUpdated = await _productClient.ReduceStockAsync(...);
    _context.Orders.Add(order);
    await _context.SaveChangesAsync();
}
catch
{
    await _productClient.RestoreStockAsync(request.ProductId, request.Quantity);
    throw;
}
```

### 4. Shared Aspire Service Defaults
Common cross-cutting concerns are centralized in `microservice.ServiceDefaults`:
- **OpenTelemetry** auto-instrumentation for ASP.NET Core, HttpClient, and runtime metrics
- **Health checks** (`/health`, `/alive`) exposed only in Development
- **Service discovery** registration
- **Polly resilience** (retry, circuit-breaker, timeout) configured on all outgoing HTTP clients

### 5. API-First with Swagger
Each service exposes OpenAPI 3.0 documentation via Swagger UI in Development mode.

## Database Schema

### ProductDb (`ProductService`)
```sql
CREATE TABLE Products (
    Id INT PRIMARY KEY IDENTITY,
    Name NVARCHAR(MAX) NOT NULL,
    Price DECIMAL(18,2) NOT NULL,
    StockQuantity INT NOT NULL
);
```

### OrderDb (`OrderService`)
```sql
CREATE TABLE Orders (
    Id INT PRIMARY KEY IDENTITY,
    ProductId INT NOT NULL,
    Quantity INT NOT NULL,
    TotalPrice DECIMAL(18,2) NOT NULL,
    OrderDate DATETIME2 NOT NULL DEFAULT GETUTCDATE()
);
```

## API Reference

### ProductService

| Method | Endpoint | Description |
|---|---|---|
| GET | `/api/products` | Get all products |
| GET | `/api/products/{id}` | Get product by ID |
| POST | `/api/products` | Create a new product |
| POST | `/api/products/{id}/reduce-stock?quantity={qty}` | Reduce stock by quantity |
| POST | `/api/products/{id}/restore-stock?quantity={qty}` | Restore stock by quantity |

### OrderService

| Method | Endpoint | Description |
|---|---|---|
| GET | `/api/orders` | Get all orders |
| GET | `/api/orders/GetById?id={id}` | Get order by ID |
| POST | `/api/orders` | Create a new order |
| GET | `/api/orders/product?id={id}` | Get product details from ProductService |

### Order Creation Flow

```
Client -> POST /api/orders { ProductId, Quantity }
    |
    v
OrderService
    |
    +---> GET /api/products/{ProductId}  (validate product exists)
    |
    +---> POST /api/products/{id}/reduce-stock?quantity={qty}
    |
    +---> INSERT INTO Orders (ProductId, Quantity, TotalPrice)
    |
    v
  201 Created
```

## Running the Project

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server (local or remote)
- Visual Studio 2022 / VS Code with C# Dev Kit

### Configure Connection Strings
Update `appsettings.json` in each service:

**ProductService** (`Services/ProductService/appsettings.json`):
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=CKS-PC;Database=ProductDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;"
  }
}
```

**OrderService** (`Services/OrderService/appsettings.json`):
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=CKS-PC;Database=OrderDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;"
  }
}
```

### Option A: Run with Aspire (Recommended)

```bash
dotnet run --project microservice.AppHost/microservice.AppHost.csproj
```

Aspire will:
- Start all registered services
- Assign ports automatically
- Enable service discovery
- Expose the Aspire dashboard for observability

### Option B: Run Services Individually

```bash
# Terminal 1 - ProductService
dotnet run --project Services/ProductService/ProductService.csproj

# Terminal 2 - OrderService
dotnet run --project Services/OrderService/OrderService.csproj
```

### Apply EF Core Migrations

```bash
# ProductService
dotnet ef database update --project Services/ProductService/ProductService.csproj

# OrderService
dotnet ef database update --project Services/OrderService/OrderService.csproj
```

## Observability

### OpenTelemetry
All services emit telemetry data:
- **Metrics**: ASP.NET Core requests, HttpClient calls, .NET runtime
- **Traces**: Distributed traces across service boundaries (excluding health checks)
- **Logs**: Structured logs with scopes

Configure export endpoint via environment variable:
```bash
OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:4317
```

### Health Checks
- `GET /health` - Full readiness check
- `GET /alive` - Liveness check (self-check only)

Health endpoints are **only exposed in Development** for security.

## Resilience Patterns

Outgoing HTTP calls from `OrderService` to `ProductService` are automatically wrapped with:
- **Retry** with exponential back-off
- **Circuit Breaker**
- **Timeout**
- **Service Discovery** integration

These are configured globally via `AddStandardResilienceHandler()` in `ServiceDefaults`.

## Project Conventions

- **Target Framework**: `net10.0`
- **Nullable Reference Types**: Enabled (`<Nullable>enable</Nullable>`)
- **Implicit Usings**: Enabled
- **Layered Structure**: Controllers -> Services -> Data (DbContext)
- **Dependency Injection**: Constructor injection with interface-based services
- **Async All The Way**: All I/O operations use `async/await`

## Future Enhancements

- [ ] Complete **ApiGateway** YARP configuration for external routing
- [ ] Implement **IdentityService** with JWT authentication
- [ ] Add **Contracts** library for shared DTOs
- [ ] Implement **BuildingBlocks** for common validation, logging, and exception handling
- [ ] Add message-based communication (e.g., MassTransit + RabbitMQ) for async order processing
- [ ] Containerize services with Docker and Docker Compose
- [ ] Add integration and end-to-end tests

## License

Private / Assessment Project
