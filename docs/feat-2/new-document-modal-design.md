# New Document Modal — Design Spec

**Date:** 2026-06-03  
**Feature:** Replace browser `prompt()` with custom Blazor modal for creating WZ documents

---

## Problem

`CreateNew()` in `Documents.razor` calls `JS.InvokeAsync<string>("prompt", ...)`, which renders a native OS dialog that is inconsistent with the app's Bootstrap design.

---

## Goal

Replace the native dialog with a Bootstrap-styled Blazor modal that includes a searchable email dropdown populated from a dedicated API endpoint.

---

## Backend

### New Query: `GetContractorEmailsQuery`

- Location: `src/Sente.Modules.Warehouse/Application/Queries/GetContractorEmailsQuery.cs`
- Returns `List<string>` — unique `ContractorEmail` values from `WzDocuments`, alphabetically sorted
- Pattern: same as `GetWzDocumentsQuery` (MediatR, `IWarehouseDbContext`)

### New Endpoint

- Route: `GET /api/wz-documents/contractors`
- Handler: inline in `WarehouseEndpoints.cs`, calls `GetContractorEmailsQuery`
- Returns: `200 OK` with `string[]`

### ApiClient

- New method: `Task<List<string>> GetContractorEmailsAsync()`
- Calls `GET /api/wz-documents/contractors`

---

## Frontend

### New Component: `NewDocumentModal.razor`

- Location: `src/Sente.Blazor/Components/Pages/NewDocumentModal.razor`

**Parameters:**

| Parameter | Type | Description |
|---|---|---|
| `Visible` | `bool` | Controls modal visibility |
| `Emails` | `List<string>` | All known contractor emails |
| `OnConfirm` | `EventCallback<string>` | Called with chosen email on OK |
| `OnCancel` | `EventCallback` | Called on Cancel or backdrop click |

**Internal state:**
- `emailInput` (string) — current input value
- `showDropdown` (bool) — whether filtered list is visible
- `filteredEmails` — computed from `emailInput`: case-insensitive contains filter on `Emails`

**Behaviour:**
- Input `@oninput` → updates `emailInput`, recomputes `filteredEmails`, shows dropdown if results exist
- Click on dropdown item → sets `emailInput`, hides dropdown
- OK button: disabled when `emailInput` is empty/whitespace; on click calls `OnConfirm(emailInput)`
- Cancel button and backdrop overlay: call `OnCancel`

**Structure (Bootstrap):**
```
backdrop div (position:fixed, full screen, semi-transparent) @onclick=OnCancel
modal-dialog centered
  modal-content
    modal-header  "New Document"  ×
    modal-body
      label "Contractor Email"
      input.form-control  @bind-value / @oninput
      div.list-group (absolute, z-index above modal) — filtered items
    modal-footer
      Cancel btn-secondary
      OK btn-primary (disabled if empty)
```

### `Documents.razor` Changes

- Add `private bool showModal` field
- Add `private List<string> contractorEmails = []` field
- In `OnInitializedAsync`: load `contractorEmails = await Api.GetContractorEmailsAsync() ?? []`
- Replace `JS.InvokeAsync<string>("prompt", ...)` in `CreateNew()` with `showModal = true`
- Add `HandleModalConfirm(string email)`: creates document, navigates
- Add `HandleModalCancel()`: sets `showModal = false`
- Add `<NewDocumentModal>` element bound to above fields/handlers

---

## Out of Scope

- Validation beyond "non-empty"
- Creating new contractors via modal
- Keyboard navigation in dropdown
