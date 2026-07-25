# Microservice

A cloud-native microservices e-commerce platform built with **.NET 10**, **ASP.NET Core**, **MassTransit**, **RabbitMQ**, **SQL Server**, **YARP**, and orchestrated with **.NET Aspire**.

---

## Table of Contents

1. [Architecture Overview](#architecture-overview)
2. [Technology Stack](#technology-stack)
3. [Service Catalog](#service-catalog)
4. [Communication & Events](#communication--events)
5. [Data & Persistence](#data--persistence)
6. [Authentication & Authorization](#authentication--authorization)
7. [Observability](#observability)
8. [Project Structure](#project-structure)
9. [Getting Started](#getting-started)
10. [API Reference](#api-reference)

---

## Architecture Overview

The platform follows a **distributed microservice architecture** with an API gateway pattern. Each service owns its domain, data, and lifecycle independently, while communicating asynchronously via message broker events and synchronously through the gateway.

```
                        ┌──────────────────┐
                        │    ApiGateway    │  (YARP Reverse Proxy)
                        │  + JWT Auth      │
                        └────────┬─────────┘
                                 │
         ┌───────────────────────┼───────────────────────┐
         │                       │                       │
         ▼                       ▼                       ▼
  ┌─────────────┐       ┌─────────────┐       ┌─────────────┐
  │   Product   │       │    Order    │       │  Identity   │
  │   Service   │       │   Service   │       │   Service   │
  │             │       │             │       │             │
  │ Product DB  │       │  Order DB   │       │ Identity DB │
  └──────┬──────┘       │ + Snapshot  │       └─────────────┘
         │              └──────┬──────┘
         │                     │
         │  ProductCreatedEvent │  OrderCreatedEvent
         │                     │
         ▼                     ▼
  ┌─────────────────────────────────────┐
  │         Inventory Service           │
  │                                     │
  │          Inventory DB               │
  └─────────────────────────────────────┘

              ┌─────────────────────────────┐
              │    RabbitMQ Message Broker   │
              │    + Aspire Orchestration    │
              └─────────────────────────────┘
```

### Key Architectural Decisions

| Decision | Rationale |
|----------|-----------|
| **API Gateway** | Single entry point for clients; centralizes auth, routing, and cross-cutting concerns |
| **Event-Driven** | Decouples services; enables eventual consistency and scalable workflows |
| **Database per Service** | Service autonomy; no shared schema coupling |
| **Product Snapshot** | OrderService denormalizes product data to avoid runtime coupling and cascading failures |
| **EF Core Outbox** | Guarantees at-least-once event delivery without dual-write consistency issues |
| **Service Discovery** | Aspire + YARP removes hardcoded hostnames and simplifies local orchestration |

---

## Technology Stack

| Category | Technology | Version |
|----------|-----------|---------|
| **Runtime** | .NET | 10.0 |
| **Web Framework** | ASP.NET Core | 10.0 |
| **Orchestration** | .NET Aspire | 13.4.6 |
| **Message Broker** | RabbitMQ | (via Aspire) |
| **Messaging** | MassTransit | 9.1.2 |
| **API Gateway** | YARP (Yet Another Reverse Proxy) | 2.3.0 |
| **Databases** | SQL Server | (via Aspire) |
| **ORM** | Entity Framework Core | 10.0 |
| **Authentication** | ASP.NET Identity + JWT Bearer | 10.0 |
| **Observability** | OpenTelemetry | 1.17.0 |
| **Serialization** | MessagePack | 2.5.302 |

---

## Service Catalog

### 1. IdentityService

The central authentication and authorization authority.

- **Responsibilities**: User registration, login, JWT issuance, refresh token rotation, role management
- **Database**: `IdentityDb`
- **Auth Flow**: Password hashing (ASP.NET Identity) → JWT access token + opaque refresh token
- **Roles**: `Admin`, `Customer`
- **Default Users** (seeded on startup):
  - `admin@test.com` / `Admin@123`
  - `customer@test.com` / `Customer@123`

### 2. ApiGateway

The reverse proxy and authentication enforcement layer.

- **Responsibilities**: Route external requests to backend services, validate JWTs, service discovery
- **Library**: YARP with `AddServiceDiscoveryDestinationResolver`
- **Routes**:
  - `/api/auth/{**catch-all}` → IdentityService
  - `/api/products/{**catch-all}` → ProductService (requires auth)
  - `/api/orders/{**catch-all}` → OrderService (requires auth)

### 3. ProductService

The product catalog and inventory origin service.

- **Responsibilities**: CRUD for products, stock management, publish product lifecycle events
- **Database**: `ProductDb`
- **Events Published**: `ProductCreatedEvent` (via MassTransit outbox)
- **Stock Operations**:
  - `POST /api/products/{id}/reduce-stock`
  - `POST /api/products/{id}/restore-stock`
- **Protected Routes**: Product creation requires `Admin` role

### 4. OrderService

The order processing and fulfillment service.

- **Responsibilities**: Order creation, order retrieval, maintain product snapshots for resilience
- **Database**: `OrderDb`
- **Tables**: `Orders`, `ProductSnapshots`, `InboxState`, `OutboxMessages`, `OutboxState`
- **Events Published**: `OrderCreatedEvent` (via MassTransit outbox)
- **Events Consumed**: `ProductCreatedEvent` (maintains local snapshot)
- **Design Pattern**: **Event Sourcing** (via outbox) + **CQRS** (read via snapshot, write via command)
- **Snapshot Strategy**: When a product is created, OrderService captures a `ProductSnapshot` locally. This eliminates runtime dependency on ProductService during order creation and provides historical price integrity.

### 5. InventoryService

The inventory tracking and stock reservation service.

- **Responsibilities**: Track available stock, reserve stock on order creation, replenish on product creation
- **Database**: `inventorydb`
- **Events Consumed**:
  - `ProductCreatedEvent` → Creates `InventoryItem` with initial stock
  - `OrderCreatedEvent` → Decrements `AvailableQuantity`
- **Resilience**: RabbitMQ retry policy (`Interval(3, 5s)`) on the `inventory-test-queue`

### 6. BuildingBlocks

Shared libraries containing cross-cutting concerns.

- **Authentication**: `JwtExtensions` — reusable `AddMicroShopAuthentication()` extension for JWT Bearer configuration

### 7. Contracts

Shared event contracts (immutable records) consumed across services.

- `ProductCreatedEvent` — `(ProductId, Name, Price, InitialStock)`
- `OrderCreatedEvent` — `(OrderId, ProductId, Quantity)`

---

## Communication & Events

### Synchronous Communication

- Clients interact with services exclusively through **ApiGateway** using HTTP/REST.
- Internal service-to-service synchronous calls are intentionally minimized. Where needed, service discovery via Aspire enables direct HTTP calls.

### Asynchronous Event-Driven Communication

The platform uses **MassTransit** with **RabbitMQ** as the transport. Key patterns:

| Pattern | Implementation |
|---------|---------------|
| **Publish/Subscribe** | `ProductCreatedEvent` and `OrderCreatedEvent` are published by the origin service and consumed by interested downstream services |
| **Outbox Pattern** | ProductService and OrderService use `AddEntityFrameworkOutbox<>` to atomically persist business data and outbox messages in the same database transaction |
| **Idempotency** | OrderService checks for existing `ProductSnapshot` before inserting, preventing duplicate events from creating duplicate records |
| **Retry Policy** | InventoryService configures `Interval(3, TimeSpan.FromSeconds(5))` retry on its consumer endpoint |

### Event Flow

```
Product Created
  ProductService → [ProductCreatedEvent] → RabbitMQ
                        ├─→ OrderService (creates ProductSnapshot)
                        └─→ InventoryService (creates InventoryItem)

Order Created
  OrderService → [OrderCreatedEvent] → RabbitMQ
                        └─→ InventoryService (decrements stock)
```

---

## Data & Persistence

### Database Strategy

Each service owns a dedicated SQL Server database:

| Service | Database | Key Tables |
|---------|----------|------------|
| IdentityService | `IdentityDb` | `AspNetUsers`, `AspNetRoles`, `RefreshTokens` |
| ProductService | `ProductDb` | `Products`, `OutboxMessages`, `OutboxState`, `InboxState` |
| OrderService | `OrderDb` | `Orders`, `ProductSnapshots`, `OutboxMessages`, `OutboxState`, `InboxState` |
| InventoryService | `inventorydb` | `Inventory` |

### Resilience Patterns

- **Retry on Failure**: All DbContext configurations use `EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: 10s)` for transient SQL Server errors
- **Migrations**: EF Core migrations are applied automatically on service startup via `db.Database.Migrate()`
- **Outbox Tables**: ProductService and OrderService include MassTransit outbox state tables to ensure exactly-once event delivery semantics

---

## Authentication & Authorization

### JWT Flow

1. Client sends `POST /api/auth/register` or `POST /api/auth/login`
2. IdentityService validates credentials and returns:
   - `accessToken` (JWT, 60 min expiry)
   - `refreshToken` (opaque, 7 day expiry)
3. Client includes `Authorization: Bearer {accessToken}` on subsequent requests
4. ApiGateway validates the JWT and forwards the request to the target service
5. Services validate the token again via `AddMicroShopAuthentication()`

### Refresh Token Rotation

- On refresh, the old token is revoked and replaced by a new one
- `ReplacedByToken` links the old token to the new one
- `LogoutAll` revokes all active refresh tokens for the user

### Role-Based Access

| Role | Permissions |
|------|-------------|
| `Admin` | Create products |
| `Customer` | Place orders |

---

## Observability

All services share a common observability baseline via `microservice.ServiceDefaults`:

- **OpenTelemetry Tracing**: Distributed traces across HTTP requests and outgoing HTTP calls
- **Metrics**: ASP.NET Core runtime, HTTP client, and .NET runtime metrics
- **OTLP Export**: Configurable via `OTEL_EXPORTER_OTLP_ENDPOINT` environment variable
- **Health Checks**: `/health` (liveness + readiness) and `/alive` (liveness only) — enabled in Development by default
- **Service Discovery**: Automatic endpoint resolution for inter-service calls
- **Resilience**: Standard resilience pipeline (retry, circuit breaker, timeout) on all outgoing HTTP calls

---

## Project Structure

```
microservice/
├── aspire.config.json              # Aspire configuration (AppHost path)
├── microservice.slnx               # Solution file
├── microservice.AppHost/           # Aspire orchestration host
│   ├── AppHost.cs                  # Service wiring, resource provisioning
│   └── microservice.AppHost.csproj
├── microservice.ServiceDefaults/   # Shared Aspire defaults (OTel, health, discovery)
│   ├── Extensions.cs
│   └── microservice.ServiceDefaults.csproj
├── BuildingBlocks/                 # Shared libraries
│   ├── Authentication/
│   │   └── JwtExtensions.cs        # Reusable JWT auth setup
│   └── BuildingBlocks.csproj
├── Services/
│   ├── Contracts/                  # Shared event contracts
│   │   ├── Events/
│   │   │   ├── ProductCreatedEvent.cs
│   │   │   └── OrderCreatedEvent.cs
│   │   └── Contracts.csproj
│   ├── ApiGateway/                 # YARP reverse proxy
│   │   ├── Program.cs
│   │   ├── appsettings.json
│   │   └── ApiGateway.csproj
│   ├── ProductService/             # Product catalog
│   │   ├── Program.cs
│   │   ├── Controllers/
│   │   ├── Data/
│   │   ├── Models/
│   │   ├── Services/
│   │   ├── Migrations/
│   │   ├── Dtos/
│   │   └── ProductService.csproj
│   ├── OrderService/               # Order management
│   │   ├── Program.cs
│   │   ├── Controllers/
│   │   ├── Consumers/
│   │   ├── Data/
│   │   ├── Models/
│   │   ├── Services/
│   │   ├── Migrations/
│   │   ├── Dtos/
│   │   └── OrderService.csproj
│   ├── InventoryService/           # Inventory tracking
│   │   ├── Program.cs
│   │   ├── Consumers/
│   │   ├── Data/
│   │   ├── Models/
│   │   └── InventoryService.csproj
│   └── ...
├── IdentityService/                # Identity & auth
│   ├── Program.cs
│   ├── Controllers/
│   ├── Data/
│   ├── Models/
│   ├── Services/
│   ├── Migrations/
│   └── IdentityService.csproj
├── .gitignore
├── .github/
└── README.md
```

---

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Visual Studio 2022](https://visualstudio.microsoft.com/) or [VS Code](https://code.visualstudio.com/) with C# Dev Kit
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (for containerized workloads, if applicable)

### Running with Aspire (Recommended)

Aspire provides the fastest local development experience by provisioning infrastructure automatically.

```bash
# From the repository root
dotnet run --project microservice.AppHost/microservice.AppHost.csproj
```

This will:
1. Start SQL Server and RabbitMQ as containerized resources
2. Create the required databases
3. Apply EF Core migrations automatically
4. Seed Identity roles and default users
5. Launch all services and the dashboard

Access the **Aspire Dashboard** at `https://localhost:15888` (or the URL printed in the console).

### Running Services Individually

Each service can be run independently for focused development:

```bash
# ProductService
dotnet run --project Services/ProductService/ProductService.csproj

# OrderService
dotnet run --project Services/OrderService/OrderService.csproj

# InventoryService
dotnet run --project Services/InventoryService/InventoryService.csproj

# IdentityService
dotnet run --project Services/IdentityService/IdentityService.csproj

# ApiGateway
dotnet run --project Services/ApiGateway/ApiGateway.csproj
```

### Building the Solution

```bash
dotnet build microservice.slnx
```

### Restoring Dependencies

```bash
dotnet restore microservice.slnx
```

### Running Migrations

```bash
# IdentityService
dotnet ef --project IdentityService/IdentityService.csproj migrations add <Name>
dotnet ef --project IdentityService/IdentityService.csproj database update

# ProductService
dotnet ef --project Services/ProductService/ProductService.csproj migrations add <Name>
dotnet ef --project Services/ProductService/ProductService.csproj database update

# OrderService
dotnet ef --project Services/OrderService/OrderService.csproj migrations add <Name>
dotnet ef --project Services/OrderService/OrderService.csproj database update

# InventoryService
dotnet ef --project Services/InventoryService/InventoryService.csproj migrations add <Name>
dotnet ef --project Services/InventoryService/InventoryService.csproj database update
```

---

## API Reference

### IdentityService (`/api/auth`)

| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| POST | `/api/auth/register` | No | Register a new user |
| POST | `/api/auth/login` | No | Login and receive JWT + refresh token |
| POST | `/api/auth/refresh` | No | Refresh access token |
| POST | `/api/auth/logout-all` | Yes | Revoke all refresh tokens |

### ProductService (`/api/products`)

| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| GET | `/api/products` | Yes | Get all products |
| GET | `/api/products/{id}` | Yes | Get product by ID |
| POST | `/api/products` | Admin | Create a new product |
| POST | `/api/products/{id}/reduce-stock` | Yes | Reduce product stock |
| POST | `/api/products/{id}/restore-stock` | Yes | Restore product stock |

### OrderService (`/api/orders`)

| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| GET | `/api/orders` | Customer | Get all orders |
| GET | `/api/orders/GetById` | Customer | Get order by ID |
| POST | `/api/orders` | Customer | Create a new order |
| GET | `/api/orders/product` | Customer | Get product snapshot by ID |

### Health Endpoints

| Endpoint | Description |
|----------|-------------|
| `/health` | Liveness + readiness checks |
| `/alive` | Liveness only |

---

## Design Patterns Used

| Pattern | Where | Purpose |
|---------|-------|---------|
| **API Gateway** | ApiGateway | Centralized routing and auth |
| **Database per Service** | All services | Service autonomy and bounded context isolation |
| **Event-Driven Architecture** | All services | Decoupled asynchronous communication |
| **Outbox Pattern** | ProductService, OrderService | Reliable event publishing without dual-write issues |
| **Event Sourcing (lightweight)** | OrderService | Maintains product snapshots for historical accuracy |
| **CQRS** | OrderService | Separate read (snapshot) and write (command) models |
| **Idempotent Consumer** | OrderService `ProductCreatedConsumer` | Prevents duplicate processing |
| **Publisher / Consumer** | MassTransit | Publish/subscribe messaging |
| **Reverse Proxy** | ApiGateway (YARP) | Request forwarding and service discovery |
| **Building Block Library** | BuildingBlocks | Shared cross-cutting concerns |
| **Seeding / Bootstrap Data** | IdentityService | Pre-populated roles and users for demo |

---

## License

This project is provided as-is for assessment and educational purposes.
