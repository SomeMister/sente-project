# New Document Modal — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the native browser `prompt()` dialog with a Bootstrap-styled Blazor modal that includes a searchable email dropdown populated from a dedicated API endpoint.

**Architecture:** New `GetContractorEmailsQuery` handler reads unique emails from `WzDocuments` via `IWarehouseDbContext`. A new minimal endpoint `GET /api/wz-documents/contractors` exposes them. A new `NewDocumentModal.razor` Razor component renders a Bootstrap modal with a filtered dropdown; `Documents.razor` consumes it replacing the `JS.InvokeAsync<string>("prompt", ...)` call.

**Tech Stack:** .NET 10, Blazor Server, MediatR, Bootstrap 5, xUnit, FluentAssertions, EF Core InMemory (tests only)

---

## File Map

| Action | Path |
|---|---|
| Create | `src/Sente.Modules.Warehouse/Application/Queries/GetContractorEmailsQuery.cs` |
| Modify | `src/Sente.Api/Endpoints/WarehouseEndpoints.cs` |
| Modify | `src/Sente.Blazor/Services/ApiClient.cs` |
| Create | `src/Sente.Blazor/Components/Pages/NewDocumentModal.razor` |
| Modify | `src/Sente.Blazor/Components/Pages/Documents.razor` |
| Modify | `tests/Sente.Modules.Warehouse.Tests/Sente.Modules.Warehouse.Tests.csproj` |
| Create | `tests/Sente.Modules.Warehouse.Tests/TestWarehouseDbContext.cs` |
| Create | `tests/Sente.Modules.Warehouse.Tests/GetContractorEmailsQueryHandlerTests.cs` |

---

## Task 1: GetContractorEmailsQuery — backend query + tests

**Files:**
- Create: `src/Sente.Modules.Warehouse/Application/Queries/GetContractorEmailsQuery.cs`
- Modify: `tests/Sente.Modules.Warehouse.Tests/Sente.Modules.Warehouse.Tests.csproj`
- Create: `tests/Sente.Modules.Warehouse.Tests/TestWarehouseDbContext.cs`
- Create: `tests/Sente.Modules.Warehouse.Tests/GetContractorEmailsQueryHandlerTests.cs`

- [ ] **Step 1: Add EF InMemory package to Warehouse test project**

Open `tests/Sente.Modules.Warehouse.Tests/Sente.Modules.Warehouse.Tests.csproj` and add the package reference inside the existing `<ItemGroup>` that contains other `PackageReference` entries:

```xml
<PackageReference Include="Microsoft.EntityFrameworkCore.InMemory" Version="10.0.8" />
```

Run:
```
dotnet restore tests/Sente.Modules.Warehouse.Tests/Sente.Modules.Warehouse.Tests.csproj
```
Expected: `Restore succeeded.`

- [ ] **Step 2: Create TestWarehouseDbContext**

Create `tests/Sente.Modules.Warehouse.Tests/TestWarehouseDbContext.cs`:

```csharp
using Microsoft.EntityFrameworkCore;
using Sente.Modules.Warehouse.Application;
using Sente.Modules.Warehouse.Domain;

namespace Sente.Modules.Warehouse.Tests;

public class TestWarehouseDbContext(DbContextOptions<TestWarehouseDbContext> options)
    : DbContext(options), IWarehouseDbContext
{
    public DbSet<WzDocument> WzDocuments => Set<WzDocument>();
    public DbSet<WzLineItem> WzLineItems => Set<WzLineItem>();
}
```

- [ ] **Step 3: Write failing tests**

Create `tests/Sente.Modules.Warehouse.Tests/GetContractorEmailsQueryHandlerTests.cs`:

```csharp
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Sente.Modules.Warehouse.Application.Queries;
using Sente.Modules.Warehouse.Domain;

namespace Sente.Modules.Warehouse.Tests;

public class GetContractorEmailsQueryHandlerTests
{
    private static TestWarehouseDbContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<TestWarehouseDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new TestWarehouseDbContext(options);
    }

    [Fact]
    public async Task Handle_NoDocuments_ReturnsEmptyList()
    {
        await using var db = CreateContext(nameof(Handle_NoDocuments_ReturnsEmptyList));
        var handler = new GetContractorEmailsQueryHandler(db);

        var result = await handler.Handle(new GetContractorEmailsQuery(), CancellationToken.None);

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_MultipleDocumentsSameEmail_ReturnsSingleEmail()
    {
        await using var db = CreateContext(nameof(Handle_MultipleDocumentsSameEmail_ReturnsSingleEmail));
        db.WzDocuments.Add(WzDocument.Create("a@example.com", "WZ/2026/0001"));
        db.WzDocuments.Add(WzDocument.Create("a@example.com", "WZ/2026/0002"));
        await db.SaveChangesAsync();
        var handler = new GetContractorEmailsQueryHandler(db);

        var result = await handler.Handle(new GetContractorEmailsQuery(), CancellationToken.None);

        result.Should().ContainSingle().Which.Should().Be("a@example.com");
    }

    [Fact]
    public async Task Handle_MultipleDistinctEmails_ReturnsSortedList()
    {
        await using var db = CreateContext(nameof(Handle_MultipleDistinctEmails_ReturnsSortedList));
        db.WzDocuments.Add(WzDocument.Create("z@example.com", "WZ/2026/0001"));
        db.WzDocuments.Add(WzDocument.Create("a@example.com", "WZ/2026/0002"));
        db.WzDocuments.Add(WzDocument.Create("m@example.com", "WZ/2026/0003"));
        await db.SaveChangesAsync();
        var handler = new GetContractorEmailsQueryHandler(db);

        var result = await handler.Handle(new GetContractorEmailsQuery(), CancellationToken.None);

        result.Should().BeInAscendingOrder();
        result.Should().HaveCount(3);
    }
}
```

- [ ] **Step 4: Run tests to verify they fail**

```
dotnet test tests/Sente.Modules.Warehouse.Tests --filter "GetContractorEmailsQueryHandlerTests"
```
Expected: FAIL — `GetContractorEmailsQueryHandler` does not exist yet.

- [ ] **Step 5: Create GetContractorEmailsQuery handler**

Create `src/Sente.Modules.Warehouse/Application/Queries/GetContractorEmailsQuery.cs`:

```csharp
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Sente.Modules.Warehouse.Application.Queries;

public record GetContractorEmailsQuery : IRequest<List<string>>;

public class GetContractorEmailsQueryHandler : IRequestHandler<GetContractorEmailsQuery, List<string>>
{
    private readonly IWarehouseDbContext _db;

    public GetContractorEmailsQueryHandler(IWarehouseDbContext db) => _db = db;

    public async Task<List<string>> Handle(GetContractorEmailsQuery request, CancellationToken ct) =>
        await _db.WzDocuments
            .Select(d => d.ContractorEmail)
            .Distinct()
            .OrderBy(e => e)
            .ToListAsync(ct);
}
```

- [ ] **Step 6: Run tests to verify they pass**

```
dotnet test tests/Sente.Modules.Warehouse.Tests --filter "GetContractorEmailsQueryHandlerTests"
```
Expected: PASS — all 3 tests green.

- [ ] **Step 7: Commit**

```bash
git add src/Sente.Modules.Warehouse/Application/Queries/GetContractorEmailsQuery.cs \
        tests/Sente.Modules.Warehouse.Tests/Sente.Modules.Warehouse.Tests.csproj \
        tests/Sente.Modules.Warehouse.Tests/TestWarehouseDbContext.cs \
        tests/Sente.Modules.Warehouse.Tests/GetContractorEmailsQueryHandlerTests.cs
git commit -m "feat: add GetContractorEmailsQuery with tests"
```

---

## Task 2: API endpoint + ApiClient method

**Files:**
- Modify: `src/Sente.Api/Endpoints/WarehouseEndpoints.cs`
- Modify: `src/Sente.Blazor/Services/ApiClient.cs`

- [ ] **Step 1: Add endpoint to WarehouseEndpoints.cs**

In `src/Sente.Api/Endpoints/WarehouseEndpoints.cs`, add this route **before** the `group.MapGet("/export", ...)` line (important: the more specific `/contractors` route must come before the catch-all pattern):

```csharp
group.MapGet("/contractors", async (IMediator mediator, CancellationToken ct) =>
    Results.Ok(await mediator.Send(new GetContractorEmailsQuery(), ct)));
```

Also add the using at the top of the file (it's already `using Sente.Modules.Warehouse.Application.Queries;` — verify it covers `GetContractorEmailsQuery`).

- [ ] **Step 2: Add GetContractorEmailsAsync to ApiClient**

In `src/Sente.Blazor/Services/ApiClient.cs`, add after `GetDocumentAsync`:

```csharp
public Task<List<string>?> GetContractorEmailsAsync() =>
    _http.GetFromJsonAsync<List<string>>("api/wz-documents/contractors");
```

- [ ] **Step 3: Build to verify**

```
dotnet build src/Sente.Api/Sente.Api.csproj
dotnet build src/Sente.Blazor/Sente.Blazor.csproj
```
Expected: `Build succeeded.` with 0 errors.

- [ ] **Step 4: Commit**

```bash
git add src/Sente.Api/Endpoints/WarehouseEndpoints.cs \
        src/Sente.Blazor/Services/ApiClient.cs
git commit -m "feat: add GET /api/wz-documents/contractors endpoint and ApiClient method"
```

---

## Task 3: NewDocumentModal.razor component

**Files:**
- Create: `src/Sente.Blazor/Components/Pages/NewDocumentModal.razor`

- [ ] **Step 1: Create the component**

Create `src/Sente.Blazor/Components/Pages/NewDocumentModal.razor`:

```razor
@if (Visible)
{
    <div class="modal-backdrop fade show" @onclick="HandleCancel"></div>
    <div class="modal fade show d-block" tabindex="-1">
        <div class="modal-dialog modal-dialog-centered">
            <div class="modal-content">
                <div class="modal-header">
                    <h5 class="modal-title">New Document</h5>
                    <button type="button" class="btn-close" @onclick="HandleCancel"></button>
                </div>
                <div class="modal-body">
                    <label class="form-label fw-semibold">Contractor Email</label>
                    <div style="position: relative;">
                        <input class="form-control"
                               value="@emailInput"
                               @oninput="HandleInput"
                               @onfocus="HandleFocus"
                               placeholder="Enter or select email..." />
                        @if (showDropdown && filteredEmails.Any())
                        {
                            <div class="list-group shadow-sm"
                                 style="position: absolute; top: 100%; left: 0; right: 0; z-index: 1060; max-height: 200px; overflow-y: auto;">
                                @foreach (var email in filteredEmails)
                                {
                                    <button type="button"
                                            class="list-group-item list-group-item-action"
                                            @onclick="() => SelectEmail(email)">
                                        @email
                                    </button>
                                }
                            </div>
                        }
                    </div>
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-secondary" @onclick="HandleCancel">Cancel</button>
                    <button type="button" class="btn btn-primary"
                            disabled="@string.IsNullOrWhiteSpace(emailInput)"
                            @onclick="HandleConfirm">
                        Create
                    </button>
                </div>
            </div>
        </div>
    </div>
}

@code {
    [Parameter] public bool Visible { get; set; }
    [Parameter] public List<string> Emails { get; set; } = [];
    [Parameter] public EventCallback<string> OnConfirm { get; set; }
    [Parameter] public EventCallback OnCancel { get; set; }

    private string emailInput = "";
    private bool showDropdown = false;

    private IEnumerable<string> filteredEmails => Emails
        .Where(e => e.Contains(emailInput, StringComparison.OrdinalIgnoreCase))
        .Take(10);

    protected override void OnParametersSet()
    {
        if (!Visible)
        {
            emailInput = "";
            showDropdown = false;
        }
    }

    private void HandleInput(ChangeEventArgs e)
    {
        emailInput = e.Value?.ToString() ?? "";
        showDropdown = true;
    }

    private void HandleFocus()
    {
        showDropdown = true;
    }

    private void SelectEmail(string email)
    {
        emailInput = email;
        showDropdown = false;
    }

    private async Task HandleConfirm()
    {
        if (string.IsNullOrWhiteSpace(emailInput)) return;
        showDropdown = false;
        await OnConfirm.InvokeAsync(emailInput);
        emailInput = "";
    }

    private async Task HandleCancel()
    {
        showDropdown = false;
        emailInput = "";
        await OnCancel.InvokeAsync();
    }
}
```

- [ ] **Step 2: Build to verify**

```
dotnet build src/Sente.Blazor/Sente.Blazor.csproj
```
Expected: `Build succeeded.` with 0 errors.

- [ ] **Step 3: Commit**

```bash
git add src/Sente.Blazor/Components/Pages/NewDocumentModal.razor
git commit -m "feat: add NewDocumentModal Blazor component"
```

---

## Task 4: Wire up Documents.razor

**Files:**
- Modify: `src/Sente.Blazor/Components/Pages/Documents.razor`

- [ ] **Step 1: Update Documents.razor**

Replace the entire `@code { ... }` block and add the component reference. The full updated file:

```razor
@page "/documents"
@rendermode InteractiveServer
@inject ApiClient Api
@inject NavigationManager Nav
@inject IJSRuntime JS
@using Sente.Blazor.Services

<h2>WZ Documents</h2>

<div class="mb-3 d-flex gap-2">
    <button class="btn btn-primary" @onclick="CreateNew">+ New Document</button>
    <button class="btn btn-success" @onclick="ExportSelected"
            disabled="@(!selectedIds.Any())">
        Export Excel (@selectedIds.Count)
    </button>
</div>

@if (documents is null)
{
    <p>Loading...</p>
}
else
{
    <table class="table table-striped table-hover">
        <thead>
            <tr>
                <th></th>
                <th>Number</th>
                <th>Date</th>
                <th>Contractor Email</th>
                <th>Status</th>
                <th>Total Amount</th>
                <th>Items</th>
                <th></th>
            </tr>
        </thead>
        <tbody>
            @foreach (var doc in documents)
            {
                <tr>
                    <td>
                        <input type="checkbox" checked="@selectedIds.Contains(doc.Id)"
                               @onchange="e => ToggleSelect(doc.Id, (bool)e.Value!)" />
                    </td>
                    <td>@doc.Number</td>
                    <td>@doc.IssueDate.ToString("yyyy-MM-dd")</td>
                    <td>@doc.ContractorEmail</td>
                    <td>
                        <span class="badge @(doc.Status == "Approved" ? "bg-success" : "bg-warning text-dark")">
                            @doc.Status
                        </span>
                    </td>
                    <td>@doc.TotalAmount.ToString("N2")</td>
                    <td>@doc.ItemsList.Count</td>
                    <td>
                        <button class="btn btn-sm btn-outline-primary"
                                @onclick='() => Nav.NavigateTo($"/documents/{doc.Id}")'>
                            Open
                        </button>
                    </td>
                </tr>
            }
        </tbody>
    </table>
}

<NewDocumentModal Visible="showModal"
                  Emails="contractorEmails"
                  OnConfirm="HandleModalConfirm"
                  OnCancel="HandleModalCancel" />

@code {
    private List<WzDocumentDto>? documents;
    private HashSet<Guid> selectedIds = new();
    private bool showModal = false;
    private List<string> contractorEmails = [];

    protected override async Task OnInitializedAsync()
    {
        documents = await Api.GetDocumentsAsync();
        contractorEmails = await Api.GetContractorEmailsAsync() ?? [];
    }

    private void CreateNew()
    {
        showModal = true;
    }

    private async Task HandleModalConfirm(string email)
    {
        showModal = false;
        var id = await Api.CreateDocumentAsync(email);
        Nav.NavigateTo($"/documents/{id}");
    }

    private void HandleModalCancel()
    {
        showModal = false;
    }

    private void ToggleSelect(Guid id, bool selected)
    {
        if (selected) selectedIds.Add(id);
        else selectedIds.Remove(id);
    }

    private async Task ExportSelected()
    {
        var bytes = await Api.ExportDocumentsAsync(selectedIds);
        var base64 = Convert.ToBase64String(bytes);
        await JS.InvokeVoidAsync("downloadFile", "wz-documents.xlsx",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", base64);
    }
}
```

- [ ] **Step 2: Build to verify**

```
dotnet build src/Sente.Blazor/Sente.Blazor.csproj
```
Expected: `Build succeeded.` with 0 errors.

- [ ] **Step 3: Run all tests**

```
dotnet test
```
Expected: all tests pass.

- [ ] **Step 4: Commit**

```bash
git add src/Sente.Blazor/Components/Pages/Documents.razor
git commit -m "feat: replace prompt() with NewDocumentModal in Documents page"
```
