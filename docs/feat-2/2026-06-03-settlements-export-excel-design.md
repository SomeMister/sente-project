# Design: Export Excel on Settlements Page

**Date:** 2026-06-03  
**Branch:** feat/2-wms-modular-monolith  
**Approach:** Mirror WZ Documents export pattern (checkboxes + server-side ClosedXML)

---

## Architecture

Three files modified, no new files created. Pattern is identical to the existing WZ Documents export.

```
User checks rows → Settlements.razor (selectedIds HashSet)
  → ExportSelected() → ApiClient.ExportSettlementsAsync(ids)
  → GET /api/finance/settlements/export?ids=id1,id2,...
  → FinanceEndpoints: ClosedXML → Results.File(.xlsx)
  → JS downloadFile() → browser download
```

---

## Components

### Settlements.razor
- Add checkbox column (leftmost, no header label)
- Add toolbar above table: `<button "Export Excel (@selectedIds.Count)" disabled when selectedIds empty>`
- Add `@inject IJSRuntime JS`
- State: `HashSet<Guid> selectedIds = new()`
- Methods: `ToggleSelect(Guid id, bool selected)`, `async Task ExportSelected()`
- `ExportSelected` calls `Api.ExportSettlementsAsync(selectedIds)`, converts to base64, calls `JS.InvokeVoidAsync("downloadFile", "settlements.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", base64)`

### ApiClient.cs
- New method `ExportSettlementsAsync(IEnumerable<Guid> ids)`:
  - Returns `byte[]`
  - Early return `[]` if ids is empty
  - GET `api/finance/settlements/export?ids={comma-joined-ids}`

### FinanceEndpoints.cs
- New `GET /export` in the settlements group
- Query param: `string? ids` (comma-separated GUIDs)
- Returns 400 if ids missing or any GUID invalid
- Fetches settlements by IDs via `GetSettlementsByIdsQuery`
- ClosedXML worksheet "Settlements" with columns:
  1. WZ Number
  2. Contractor Email
  3. Amount (numeric, double cast)
  4. Status
  5. Created At (formatted `yyyy-MM-dd HH:mm`)
- `ws.Columns().AdjustToContents()`
- Returns `Results.File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "settlements.xlsx")`

---

## New Query

`GetSettlementsByIdsQuery(List<Guid> Ids)` in `Sente.Modules.Finance` — mirrors existing `GetWzDocumentsByIdsQuery` in Warehouse.

Handler filters `DbSet<Settlement>` by `id IN (ids)`, projects to `SettlementDto`.

---

## Data Flow

```
[Settlements.razor]
  selectedIds: HashSet<Guid>
  ExportSelected() →
    bytes = await Api.ExportSettlementsAsync(selectedIds)
    base64 = Convert.ToBase64String(bytes)
    await JS.InvokeVoidAsync("downloadFile", "settlements.xlsx", mime, base64)

[ApiClient]
  ExportSettlementsAsync(ids) →
    GET api/finance/settlements/export?ids=<csv-guids>
    returns byte[]

[FinanceEndpoints GET /export]
  parse ids → GetSettlementsByIdsQuery → ClosedXML → Results.File
```

---

## Error Handling

- Empty `ids` param → 400 Bad Request
- Invalid GUID in list → 400 Bad Request
- No settlements found for given IDs → empty Excel (0 data rows, headers only)

---

## Out of Scope

- Filtering by status before export
- Pagination / server-side sorting
- Export from SettlementDetail page
