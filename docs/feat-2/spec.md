# WMS Modular Monolith — Design Spec

**Issue:** #2  
**Date:** 2026-06-03  
**Stack:** .NET 8, Blazor Server, SQLite, EF Core, MediatR, xUnit, ClosedXML

---

## 1. Solution Structure

```
Sente.sln
├── src/
│   ├── Sente.Api/                     # ASP.NET Core Web API, Program.cs, AppDbContext
│   ├── Sente.Blazor/                  # Blazor Server, document/settlement views
│   ├── Sente.Modules.Warehouse/       # WZ documents, line items
│   └── Sente.Modules.Finance/         # Settlements, credit limit settings
└── tests/
    ├── Sente.Modules.Warehouse.Tests/
    └── Sente.Modules.Finance.Tests/
```

**Dependency rules:**
- `Sente.Api` references both modules — registers DI, migrations, MediatR
- `Sente.Blazor` calls `Sente.Api` via HttpClient
- Modules do NOT reference each other — communicate only via MediatR
- One `AppDbContext` in `Sente.Api`; each module registers its own entity configurations

---

## 2. Domain Model

### Warehouse Module

**WzDocument**
| Field | Type | Notes |
|---|---|---|
| Id | Guid | PK |
| Number | string | Auto-generated: `WZ/YYYY/NNNN` |
| IssueDate | DateOnly | Set on creation |
| ContractorEmail | string | B2B contractor identifier |
| Status | enum | `Draft` / `Approved` |
| ItemsList | List\<WzLineItem\> | Navigation property |

**WzLineItem**
| Field | Type | Notes |
|---|---|---|
| Id | Guid | PK |
| WzDocumentId | Guid | FK → WzDocument |
| ProductName | string | |
| UnitPrice | decimal | Can have fractional part |
| Quantity | int | |

**DB tables:** `wh_wz_documents`, `wh_wz_line_items`

### Finance Module

**Settlement**
| Field | Type | Notes |
|---|---|---|
| Id | Guid | PK |
| ContractorEmail | string | Matches WzDocument.ContractorEmail |
| Amount | decimal | Total value of WZ document |
| Status | enum | `Unpaid` / `Paid` |
| WzDocumentId | Guid | Loose reference — no FK constraint |
| WzDocumentNumber | string | For display |
| CreatedAt | DateTime | |

**Settings**
| Field | Type | Notes |
|---|---|---|
| Id | Guid | PK |
| CreditLimit | decimal | Single row, global limit |

**DB tables:** `fin_settlements`, `fin_settings`

> Cross-module FK (`fin_settlements → wh_wz_documents`) intentionally omitted — modules must not be coupled at DB level.

---

## 3. Business Rules

1. WZ document created with `Status = Draft`, auto-number, today's date
2. Items can only be added/removed when `Status = Draft`
3. On approve:
   - Document must have at least one item
   - Send `CreateSettlementCommand` via MediatR to Finance module
   - Finance checks: `SUM(unpaid settlements for email) + newAmount <= CreditLimit`
   - If exceeds → return error, document stays `Draft`
   - If ok → create `Settlement` (Unpaid), set document `Status = Approved`
4. CreditLimit stored in DB, configurable via API endpoint

---

## 4. API Endpoints

### Warehouse
| Method | Path | Description |
|---|---|---|
| POST | `/api/wz-documents` | Create document `{ contractorEmail }` |
| GET | `/api/wz-documents` | All documents with items |
| GET | `/api/wz-documents/{id}` | Single document with items |
| POST | `/api/wz-documents/{id}/items` | Add item `{ productName, unitPrice, quantity }` |
| DELETE | `/api/wz-documents/{id}/items/{itemId}` | Remove item |
| POST | `/api/wz-documents/{id}/approve` | Approve document |
| GET | `/api/wz-documents/export` | Export selected to Excel `?ids=...` |

### Finance
| Method | Path | Description |
|---|---|---|
| GET | `/api/finance/settlements` | All settlements |
| GET | `/api/finance/settlements/{id}` | Single settlement |
| POST | `/api/finance/settlements/{id}/pay` | Mark as Paid |
| GET | `/api/finance/settings` | Get credit limit |
| PUT | `/api/finance/settings` | Update credit limit `{ creditLimit }` |

---

## 5. Frontend (Blazor Server)

**Tab: Documents** (`/documents`)
- Grid: Number, IssueDate, ContractorEmail, Status, TotalAmount, ItemCount
- Checkbox column for multi-select → Export to Excel button
- Button: New Document

**Document detail** (`/documents/new`, `/documents/{id}`)
- Create new or edit existing Draft document
- Add/remove line items (only when Draft)
- Approve button (only when Draft + has items)

**Tab: Settlements** (`/settlements`)
- Grid: WzDocumentNumber, ContractorEmail, Amount, Status, CreatedAt

**Settlement detail** (`/settlements/{id}`)
- Read-only view
- Shows credit limit warning if total unpaid approaches/exceeds limit
- "Opłacone" button → marks settlement as Paid (only when Unpaid)

**Settings** (accessible from nav)
- Display and edit CreditLimit

---

## 6. Inter-Module Communication

MediatR used as in-process message bus:

```
ApproveWzDocumentCommandHandler (Warehouse)
  → sends CreateSettlementCommand { contractorEmail, amount, wzDocumentId, wzDocumentNumber }
    → CreateSettlementCommandHandler (Finance)
      → checks credit limit
      → returns Result (success | creditLimitExceeded)
  → on success: sets WzDocument.Status = Approved
  → on failure: returns 422 Unprocessable Entity
```

---

## 7. Unit Tests

### Sente.Modules.Warehouse.Tests
- `CreateDocument_ShouldHaveUniqueNumber`
- `AddItem_ToDraftDocument_ShouldSucceed`
- `AddItem_ToApprovedDocument_ShouldThrow`
- `RemoveItem_FromDraftDocument_ShouldSucceed`
- `RemoveItem_FromApprovedDocument_ShouldThrow`
- `Approve_WithItems_ShouldSucceed`
- `Approve_WithNoItems_ShouldThrow`
- `Approve_AlreadyApproved_ShouldThrow`

### Sente.Modules.Finance.Tests
- `CheckCredit_BelowLimit_ShouldAllowApproval`
- `CheckCredit_ExceedsLimit_ShouldRejectApproval`
- `CheckCredit_ExactlyAtLimit_ShouldAllowApproval`
- `MarkAsPaid_UnpaidSettlement_ShouldSucceed`
- `MarkAsPaid_AlreadyPaid_ShouldThrow`

**Framework:** xUnit + FluentAssertions

---

## 8. Key Dependencies

| Package | Module | Purpose |
|---|---|---|
| `MediatR` | All | Inter-module communication |
| `Microsoft.EntityFrameworkCore.Sqlite` | Api | SQLite provider |
| `Microsoft.EntityFrameworkCore.Tools` | Api | Migrations |
| `ClosedXML` | Api | Excel export |
| `xunit` | Tests | Test framework |
| `FluentAssertions` | Tests | Assertions |
