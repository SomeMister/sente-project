# Sente WMS

Warehouse management system built as a modular monolith in .NET 10. Manages WZ (warehouse release) documents and contractor settlements with a credit limit check on document approval.

## Architecture

Two business modules share a single SQLite database. Modules never reference each other — all cross-module calls go through MediatR as an in-process message bus.

```
Sente.slnx
├── src/
│   ├── Sente.Api/                    # ASP.NET Core host: DI, migrations, endpoints
│   ├── Sente.Blazor/                 # Blazor Server frontend
│   ├── Sente.SharedKernel/           # Shared MediatR event contracts
│   ├── Sente.Modules.Warehouse/      # WZ documents and line items
│   └── Sente.Modules.Finance/        # Settlements and credit limit settings
└── tests/
    ├── Sente.Modules.Warehouse.Tests/
    └── Sente.Modules.Finance.Tests/
```

**Dependency rules:**
- `Sente.Api` references both modules — registers DI, EF Core, MediatR, Minimal API endpoints
- `Sente.Blazor` calls `Sente.Api` via `HttpClient` only (no project reference to modules)
- Modules **do not** reference each other; communicate only via MediatR commands
- One `AppDbContext` in `Sente.Api` implements both `IWarehouseDbContext` and `IFinanceDbContext`

### Approval flow (inter-module communication)

```
POST /api/wz-documents/{id}/approve
  → ApproveWzDocumentCommandHandler (Warehouse)
      → sends CreateSettlementCommand via IMediator
          → CreateSettlementCommandHandler (Finance)
              → checks: SUM(unpaid for email) + newAmount ≤ CreditLimit
              → success: creates Settlement (Unpaid)
              → failure: returns error message
      → on success: WzDocument.Status = Approved, SaveChanges
      → on failure: returns 422 Unprocessable Entity
```

## Tech stack

| Component    | Technology                     |
|--------------|-------------------------------|
| Runtime      | .NET 10                        |
| Backend      | ASP.NET Core Minimal API       |
| Frontend     | Blazor Server (Interactive)    |
| ORM          | EF Core 10 + SQLite            |
| Messaging    | MediatR 12                     |
| Excel export | ClosedXML                      |
| Tests        | xUnit + FluentAssertions       |

## Domain

### Warehouse module — tables `wh_*`

**WzDocument** — warehouse release document  
- Auto-numbered: `WZ/YYYY/NNNN`  
- Status: `Draft` → `Approved`  
- Items can only be added or removed while `Draft`  
- Approval requires at least one item and a passing credit check

**WzLineItem** — line item (product name, unit price, quantity)

### Finance module — tables `fin_*`

**Settlement** — created automatically on WzDocument approval  
- Status: `Unpaid` → `Paid`

**AppSettings** — single-row global config  
- `CreditLimit` (default: 10 000); configurable via API

## API reference

### Warehouse — `/api/wz-documents`

| Method | Path | Body | Description |
|--------|------|------|-------------|
| `POST` | `/` | `{ contractorEmail }` | Create document |
| `GET` | `/` | — | All documents with items |
| `GET` | `/{id}` | — | Single document |
| `POST` | `/{id}/items` | `{ productName, unitPrice, quantity }` | Add item |
| `DELETE` | `/{id}/items/{itemId}` | — | Remove item |
| `POST` | `/{id}/approve` | — | Approve (422 if credit exceeded) |
| `GET` | `/export?ids=id1,id2` | — | Export selected to Excel |

### Finance — `/api/finance`

| Method | Path | Body | Description |
|--------|------|------|-------------|
| `GET` | `/settlements` | — | All settlements |
| `GET` | `/settlements/{id}` | — | Single settlement |
| `POST` | `/settlements/{id}/pay` | — | Mark as Paid |
| `GET` | `/settings` | — | Get credit limit |
| `PUT` | `/settings` | `{ creditLimit }` | Update credit limit |

## Running the application

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)

### 1. Start the API

```bash
dotnet run --project src/Sente.Api
```

- HTTP: http://localhost:5299  
- HTTPS: https://localhost:7225  
- Swagger UI: http://localhost:5299/swagger

On first start, EF Core migrations run automatically and the default credit limit (10 000) is seeded.

### 2. Start the Blazor frontend

```bash
dotnet run --project src/Sente.Blazor
```

- HTTP: http://localhost:5249  
- HTTPS: https://localhost:7026

Blazor connects to the API at the URL set in `src/Sente.Blazor/appsettings.json` (`ApiBaseUrl`, default `http://localhost:5299/`).

### Running tests

```bash
dotnet test Sente.slnx
```

All tests are pure unit tests with no database or external dependencies.

## Database

SQLite file `sente.db` is created in `src/Sente.Api/` on first run.

| Table | Module |
|---|---|
| `wh_wz_documents` | Warehouse |
| `wh_wz_line_items` | Warehouse |
| `fin_settlements` | Finance |
| `fin_settings` | Finance |

To reset the database:

```bash
Remove-Item src/Sente.Api/sente.db
dotnet run --project src/Sente.Api
```
