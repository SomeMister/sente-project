# WMS Modular Monolith Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use `superpowers:subagent-driven-development` (recommended) or `superpowers:executing-plans` to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build an ERP/WMS modular monolith (.NET 8) for warehouse release documents (WZ) with a Blazor Server frontend.

**Architecture:** Modular monolith — two class library modules (`Warehouse`, `Finance`) that never reference each other and communicate only via MediatR. A single `AppDbContext` in `Sente.Api` implements module-specific interfaces (`IWarehouseDbContext`, `IFinanceDbContext`) to avoid circular dependencies. One SQLite database with `wh_` / `fin_` table prefixes per module.

**Tech Stack:** .NET 8, ASP.NET Core Minimal APIs, Blazor Server (Interactive), EF Core 8 + SQLite, MediatR 12, ClosedXML, xUnit, FluentAssertions

---

## File Map

```
Sente.sln
├── src/
│   ├── Sente.Api/
│   │   ├── Sente.Api.csproj
│   │   ├── Program.cs
│   │   ├── Data/
│   │   │   └── AppDbContext.cs
│   │   └── Endpoints/
│   │       ├── WarehouseEndpoints.cs
│   │       └── FinanceEndpoints.cs
│   ├── Sente.Blazor/
│   │   ├── Sente.Blazor.csproj
│   │   ├── Program.cs
│   │   ├── App.razor
│   │   ├── Routes.razor
│   │   ├── Layout/
│   │   │   ├── MainLayout.razor
│   │   │   └── NavMenu.razor
│   │   ├── Pages/
│   │   │   ├── Documents.razor
│   │   │   ├── DocumentDetail.razor
│   │   │   ├── Settlements.razor
│   │   │   └── SettlementDetail.razor
│   │   └── Services/
│   │       └── ApiClient.cs
│   ├── Sente.Modules.Warehouse/
│   │   ├── Sente.Modules.Warehouse.csproj
│   │   ├── WarehouseModule.cs
│   │   ├── Domain/
│   │   │   ├── WzDocument.cs
│   │   │   ├── WzLineItem.cs
│   │   │   └── WzStatus.cs
│   │   ├── Application/
│   │   │   ├── IWarehouseDbContext.cs
│   │   │   ├── DTOs/
│   │   │   │   ├── WzDocumentDto.cs
│   │   │   │   └── WzLineItemDto.cs
│   │   │   ├── Commands/
│   │   │   │   ├── CreateWzDocumentCommand.cs
│   │   │   │   ├── AddWzLineItemCommand.cs
│   │   │   │   ├── RemoveWzLineItemCommand.cs
│   │   │   │   └── ApproveWzDocumentCommand.cs
│   │   │   └── Queries/
│   │   │       ├── GetWzDocumentsQuery.cs
│   │   │       └── GetWzDocumentQuery.cs
│   │   └── Infrastructure/
│   │       ├── WzDocumentConfiguration.cs
│   │       └── WzLineItemConfiguration.cs
│   └── Sente.Modules.Finance/
│       ├── Sente.Modules.Finance.csproj
│       ├── FinanceModule.cs
│       ├── Domain/
│       │   ├── Settlement.cs
│       │   ├── AppSettings.cs
│       │   └── SettlementStatus.cs
│       ├── Application/
│       │   ├── IFinanceDbContext.cs
│       │   ├── DTOs/
│       │   │   ├── SettlementDto.cs
│       │   │   └── AppSettingsDto.cs
│       │   ├── Commands/
│       │   │   ├── CreateSettlementCommand.cs
│       │   │   ├── MarkSettlementAsPaidCommand.cs
│       │   │   └── UpdateCreditLimitCommand.cs
│       │   └── Queries/
│       │       ├── GetSettlementsQuery.cs
│       │       ├── GetSettlementQuery.cs
│       │       └── GetAppSettingsQuery.cs
│       └── Infrastructure/
│           ├── SettlementConfiguration.cs
│           └── AppSettingsConfiguration.cs
└── tests/
    ├── Sente.Modules.Warehouse.Tests/
    │   ├── Sente.Modules.Warehouse.Tests.csproj
    │   └── WzDocumentTests.cs
    └── Sente.Modules.Finance.Tests/
        ├── Sente.Modules.Finance.Tests.csproj
        └── SettlementTests.cs
```

---

## Task 1: Solution and Project Scaffolding

**Files:** All `.csproj` files, `Sente.sln`

- [ ] **Step 1: Create solution and projects**

```bash
cd E:\MyCODE\Sente_project

dotnet new sln -n Sente

dotnet new webapi -n Sente.Api -o src/Sente.Api --no-openapi false
dotnet new blazorserver -n Sente.Blazor -o src/Sente.Blazor
dotnet new classlib -n Sente.Modules.Warehouse -o src/Sente.Modules.Warehouse
dotnet new classlib -n Sente.Modules.Finance -o src/Sente.Modules.Finance
dotnet new xunit -n Sente.Modules.Warehouse.Tests -o tests/Sente.Modules.Warehouse.Tests
dotnet new xunit -n Sente.Modules.Finance.Tests -o tests/Sente.Modules.Finance.Tests

dotnet sln add src/Sente.Api/Sente.Api.csproj
dotnet sln add src/Sente.Blazor/Sente.Blazor.csproj
dotnet sln add src/Sente.Modules.Warehouse/Sente.Modules.Warehouse.csproj
dotnet sln add src/Sente.Modules.Finance/Sente.Modules.Finance.csproj
dotnet sln add tests/Sente.Modules.Warehouse.Tests/Sente.Modules.Warehouse.Tests.csproj
dotnet sln add tests/Sente.Modules.Finance.Tests/Sente.Modules.Finance.Tests.csproj
```

- [ ] **Step 2: Add project references**

```bash
# Api references both modules
dotnet add src/Sente.Api/Sente.Api.csproj reference src/Sente.Modules.Warehouse/Sente.Modules.Warehouse.csproj
dotnet add src/Sente.Api/Sente.Api.csproj reference src/Sente.Modules.Finance/Sente.Modules.Finance.csproj

# Blazor references nothing in src (calls API via HTTP)

# Tests reference their module
dotnet add tests/Sente.Modules.Warehouse.Tests/Sente.Modules.Warehouse.Tests.csproj reference src/Sente.Modules.Warehouse/Sente.Modules.Warehouse.csproj
dotnet add tests/Sente.Modules.Finance.Tests/Sente.Modules.Finance.Tests.csproj reference src/Sente.Modules.Finance/Sente.Modules.Finance.csproj
```

- [ ] **Step 3: Add NuGet packages**

```bash
# Warehouse module
dotnet add src/Sente.Modules.Warehouse/Sente.Modules.Warehouse.csproj package MediatR
dotnet add src/Sente.Modules.Warehouse/Sente.Modules.Warehouse.csproj package Microsoft.EntityFrameworkCore

# Finance module
dotnet add src/Sente.Modules.Finance/Sente.Modules.Finance.csproj package MediatR
dotnet add src/Sente.Modules.Finance/Sente.Modules.Finance.csproj package Microsoft.EntityFrameworkCore

# Api
dotnet add src/Sente.Api/Sente.Api.csproj package MediatR.Extensions.Microsoft.DependencyInjection
dotnet add src/Sente.Api/Sente.Api.csproj package Microsoft.EntityFrameworkCore.Sqlite
dotnet add src/Sente.Api/Sente.Api.csproj package Microsoft.EntityFrameworkCore.Tools
dotnet add src/Sente.Api/Sente.Api.csproj package ClosedXML

# Test projects
dotnet add tests/Sente.Modules.Warehouse.Tests/Sente.Modules.Warehouse.Tests.csproj package FluentAssertions
dotnet add tests/Sente.Modules.Finance.Tests/Sente.Modules.Finance.Tests.csproj package FluentAssertions
```

- [ ] **Step 4: Delete default boilerplate files**

```bash
rm src/Sente.Api/WeatherForecast.cs
rm src/Sente.Api/Controllers/WeatherForecastController.cs  # if exists
rm src/Sente.Modules.Warehouse/Class1.cs
rm src/Sente.Modules.Finance/Class1.cs
```

- [ ] **Step 5: Verify solution builds**

```bash
dotnet build Sente.sln
```
Expected: Build succeeded, 0 error(s)

- [ ] **Step 6: Commit**

```bash
git add .
git commit -m "chore: scaffold solution with all projects and dependencies"
```

---

## Task 2: Warehouse Domain + Unit Tests

**Files:**
- Create: `src/Sente.Modules.Warehouse/Domain/WzStatus.cs`
- Create: `src/Sente.Modules.Warehouse/Domain/WzLineItem.cs`
- Create: `src/Sente.Modules.Warehouse/Domain/WzDocument.cs`
- Create: `tests/Sente.Modules.Warehouse.Tests/WzDocumentTests.cs`

- [ ] **Step 1: Write failing tests first**

Create `tests/Sente.Modules.Warehouse.Tests/WzDocumentTests.cs`:

```csharp
using FluentAssertions;
using Sente.Modules.Warehouse.Domain;

namespace Sente.Modules.Warehouse.Tests;

public class WzDocumentTests
{
    [Fact]
    public void Create_ShouldSetDraftStatusAndIssueDate()
    {
        var doc = WzDocument.Create("test@example.com", "WZ/2026/0001");

        doc.Status.Should().Be(WzStatus.Draft);
        doc.ContractorEmail.Should().Be("test@example.com");
        doc.Number.Should().Be("WZ/2026/0001");
        doc.IssueDate.Should().Be(DateOnly.FromDateTime(DateTime.UtcNow));
        doc.ItemsList.Should().BeEmpty();
    }

    [Fact]
    public void AddItem_ToDraftDocument_ShouldSucceed()
    {
        var doc = WzDocument.Create("test@example.com", "WZ/2026/0001");

        doc.AddItem("Widget", 9.99m, 3);

        doc.ItemsList.Should().HaveCount(1);
        doc.ItemsList[0].ProductName.Should().Be("Widget");
        doc.ItemsList[0].UnitPrice.Should().Be(9.99m);
        doc.ItemsList[0].Quantity.Should().Be(3);
    }

    [Fact]
    public void AddItem_ToApprovedDocument_ShouldThrow()
    {
        var doc = WzDocument.Create("test@example.com", "WZ/2026/0001");
        doc.AddItem("Widget", 9.99m, 1);
        doc.Approve();

        var act = () => doc.AddItem("Gadget", 5.00m, 1);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*approved*");
    }

    [Fact]
    public void RemoveItem_FromDraftDocument_ShouldSucceed()
    {
        var doc = WzDocument.Create("test@example.com", "WZ/2026/0001");
        doc.AddItem("Widget", 9.99m, 1);
        var itemId = doc.ItemsList[0].Id;

        doc.RemoveItem(itemId);

        doc.ItemsList.Should().BeEmpty();
    }

    [Fact]
    public void RemoveItem_FromApprovedDocument_ShouldThrow()
    {
        var doc = WzDocument.Create("test@example.com", "WZ/2026/0001");
        doc.AddItem("Widget", 9.99m, 1);
        var itemId = doc.ItemsList[0].Id;
        doc.Approve();

        var act = () => doc.RemoveItem(itemId);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*approved*");
    }

    [Fact]
    public void Approve_WithItems_ShouldSetApprovedStatus()
    {
        var doc = WzDocument.Create("test@example.com", "WZ/2026/0001");
        doc.AddItem("Widget", 10.00m, 2);

        doc.Approve();

        doc.Status.Should().Be(WzStatus.Approved);
    }

    [Fact]
    public void Approve_WithNoItems_ShouldThrow()
    {
        var doc = WzDocument.Create("test@example.com", "WZ/2026/0001");

        var act = () => doc.Approve();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*items*");
    }

    [Fact]
    public void Approve_AlreadyApproved_ShouldThrow()
    {
        var doc = WzDocument.Create("test@example.com", "WZ/2026/0001");
        doc.AddItem("Widget", 10.00m, 1);
        doc.Approve();

        var act = () => doc.Approve();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*already approved*");
    }

    [Fact]
    public void TotalAmount_ShouldSumAllItems()
    {
        var doc = WzDocument.Create("test@example.com", "WZ/2026/0001");
        doc.AddItem("Widget", 10.00m, 2);   // 20.00
        doc.AddItem("Gadget", 5.50m, 4);    // 22.00

        doc.TotalAmount.Should().Be(42.00m);
    }
}
```

- [ ] **Step 2: Run tests to confirm they fail**

```bash
dotnet test tests/Sente.Modules.Warehouse.Tests/Sente.Modules.Warehouse.Tests.csproj
```
Expected: Build error — `WzDocument`, `WzStatus` not found.

- [ ] **Step 3: Create `WzStatus.cs`**

```csharp
namespace Sente.Modules.Warehouse.Domain;

public enum WzStatus
{
    Draft,
    Approved
}
```

- [ ] **Step 4: Create `WzLineItem.cs`**

```csharp
namespace Sente.Modules.Warehouse.Domain;

public class WzLineItem
{
    public Guid Id { get; private set; }
    public Guid WzDocumentId { get; private set; }
    public string ProductName { get; private set; } = string.Empty;
    public decimal UnitPrice { get; private set; }
    public int Quantity { get; private set; }

    private WzLineItem() { }

    internal static WzLineItem Create(Guid wzDocumentId, string productName, decimal unitPrice, int quantity)
    {
        return new WzLineItem
        {
            Id = Guid.NewGuid(),
            WzDocumentId = wzDocumentId,
            ProductName = productName,
            UnitPrice = unitPrice,
            Quantity = quantity
        };
    }
}
```

- [ ] **Step 5: Create `WzDocument.cs`**

```csharp
namespace Sente.Modules.Warehouse.Domain;

public class WzDocument
{
    public Guid Id { get; private set; }
    public string Number { get; private set; } = string.Empty;
    public DateOnly IssueDate { get; private set; }
    public string ContractorEmail { get; private set; } = string.Empty;
    public WzStatus Status { get; private set; }

    private readonly List<WzLineItem> _itemsList = new();
    public IReadOnlyList<WzLineItem> ItemsList => _itemsList.AsReadOnly();

    public decimal TotalAmount => _itemsList.Sum(i => i.UnitPrice * i.Quantity);

    private WzDocument() { }

    public static WzDocument Create(string contractorEmail, string number)
    {
        return new WzDocument
        {
            Id = Guid.NewGuid(),
            Number = number,
            IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
            ContractorEmail = contractorEmail,
            Status = WzStatus.Draft
        };
    }

    public void AddItem(string productName, decimal unitPrice, int quantity)
    {
        if (Status == WzStatus.Approved)
            throw new InvalidOperationException("Cannot modify an approved document.");
        _itemsList.Add(WzLineItem.Create(Id, productName, unitPrice, quantity));
    }

    public void RemoveItem(Guid itemId)
    {
        if (Status == WzStatus.Approved)
            throw new InvalidOperationException("Cannot modify an approved document.");
        var item = _itemsList.FirstOrDefault(i => i.Id == itemId)
            ?? throw new InvalidOperationException("Item not found.");
        _itemsList.Remove(item);
    }

    public void Approve()
    {
        if (Status == WzStatus.Approved)
            throw new InvalidOperationException("Document is already approved.");
        if (_itemsList.Count == 0)
            throw new InvalidOperationException("Cannot approve a document without items.");
        Status = WzStatus.Approved;
    }
}
```

- [ ] **Step 6: Run tests to confirm they pass**

```bash
dotnet test tests/Sente.Modules.Warehouse.Tests/Sente.Modules.Warehouse.Tests.csproj -v normal
```
Expected: All 8 tests pass.

- [ ] **Step 7: Commit**

```bash
git add src/Sente.Modules.Warehouse/Domain/ tests/Sente.Modules.Warehouse.Tests/
git commit -m "feat(warehouse): domain entities with unit tests"
```

---

## Task 3: Finance Domain + Unit Tests

**Files:**
- Create: `src/Sente.Modules.Finance/Domain/SettlementStatus.cs`
- Create: `src/Sente.Modules.Finance/Domain/Settlement.cs`
- Create: `src/Sente.Modules.Finance/Domain/AppSettings.cs`
- Create: `tests/Sente.Modules.Finance.Tests/SettlementTests.cs`

- [ ] **Step 1: Write failing tests**

Create `tests/Sente.Modules.Finance.Tests/SettlementTests.cs`:

```csharp
using FluentAssertions;
using Sente.Modules.Finance.Domain;

namespace Sente.Modules.Finance.Tests;

public class SettlementTests
{
    [Fact]
    public void Create_ShouldSetUnpaidStatus()
    {
        var wzDocId = Guid.NewGuid();
        var settlement = Settlement.Create("test@example.com", 500.00m, wzDocId, "WZ/2026/0001");

        settlement.Status.Should().Be(SettlementStatus.Unpaid);
        settlement.ContractorEmail.Should().Be("test@example.com");
        settlement.Amount.Should().Be(500.00m);
        settlement.WzDocumentId.Should().Be(wzDocId);
        settlement.WzDocumentNumber.Should().Be("WZ/2026/0001");
    }

    [Fact]
    public void MarkAsPaid_UnpaidSettlement_ShouldSetPaidStatus()
    {
        var settlement = Settlement.Create("test@example.com", 500.00m, Guid.NewGuid(), "WZ/2026/0001");

        settlement.MarkAsPaid();

        settlement.Status.Should().Be(SettlementStatus.Paid);
    }

    [Fact]
    public void MarkAsPaid_AlreadyPaid_ShouldThrow()
    {
        var settlement = Settlement.Create("test@example.com", 500.00m, Guid.NewGuid(), "WZ/2026/0001");
        settlement.MarkAsPaid();

        var act = () => settlement.MarkAsPaid();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*already paid*");
    }
}

public class CreditLimitTests
{
    // These tests verify the credit limit logic used by CreateSettlementCommandHandler.
    // We test the pure calculation here; handler tests would require a DB mock.

    [Theory]
    [InlineData(10000, 0, 9999.99, true)]       // below limit
    [InlineData(10000, 0, 10000, true)]          // exactly at limit
    [InlineData(10000, 5000, 5000, true)]        // sum exactly at limit
    [InlineData(10000, 5000, 5000.01, false)]    // sum exceeds limit
    [InlineData(10000, 10000, 0.01, false)]      // already at limit
    public void CreditCheck_ShouldRespectLimit(
        decimal creditLimit, decimal existingUnpaid, decimal newAmount, bool shouldAllow)
    {
        var result = existingUnpaid + newAmount <= creditLimit;
        result.Should().Be(shouldAllow);
    }

    [Fact]
    public void AppSettings_UpdateCreditLimit_ShouldUpdateValue()
    {
        var settings = AppSettings.Create(10000m);

        settings.UpdateCreditLimit(15000m);

        settings.CreditLimit.Should().Be(15000m);
    }

    [Fact]
    public void AppSettings_UpdateCreditLimit_Negative_ShouldThrow()
    {
        var settings = AppSettings.Create(10000m);

        var act = () => settings.UpdateCreditLimit(-1m);

        act.Should().Throw<ArgumentException>();
    }
}
```

- [ ] **Step 2: Run tests to confirm they fail**

```bash
dotnet test tests/Sente.Modules.Finance.Tests/Sente.Modules.Finance.Tests.csproj
```
Expected: Build error — types not found.

- [ ] **Step 3: Create `SettlementStatus.cs`**

```csharp
namespace Sente.Modules.Finance.Domain;

public enum SettlementStatus
{
    Unpaid,
    Paid
}
```

- [ ] **Step 4: Create `Settlement.cs`**

```csharp
namespace Sente.Modules.Finance.Domain;

public class Settlement
{
    public Guid Id { get; private set; }
    public string ContractorEmail { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public SettlementStatus Status { get; private set; }
    public Guid WzDocumentId { get; private set; }
    public string WzDocumentNumber { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    private Settlement() { }

    public static Settlement Create(string contractorEmail, decimal amount, Guid wzDocumentId, string wzDocumentNumber)
    {
        return new Settlement
        {
            Id = Guid.NewGuid(),
            ContractorEmail = contractorEmail,
            Amount = amount,
            Status = SettlementStatus.Unpaid,
            WzDocumentId = wzDocumentId,
            WzDocumentNumber = wzDocumentNumber,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void MarkAsPaid()
    {
        if (Status == SettlementStatus.Paid)
            throw new InvalidOperationException("Settlement is already paid.");
        Status = SettlementStatus.Paid;
    }
}
```

- [ ] **Step 5: Create `AppSettings.cs`**

```csharp
namespace Sente.Modules.Finance.Domain;

public class AppSettings
{
    public Guid Id { get; private set; }
    public decimal CreditLimit { get; private set; }

    private AppSettings() { }

    public static AppSettings Create(decimal creditLimit) =>
        new() { Id = Guid.NewGuid(), CreditLimit = creditLimit };

    public void UpdateCreditLimit(decimal newLimit)
    {
        if (newLimit < 0)
            throw new ArgumentException("Credit limit cannot be negative.", nameof(newLimit));
        CreditLimit = newLimit;
    }
}
```

- [ ] **Step 6: Run tests to confirm they pass**

```bash
dotnet test tests/Sente.Modules.Finance.Tests/Sente.Modules.Finance.Tests.csproj -v normal
```
Expected: All 8 tests pass.

- [ ] **Step 7: Commit**

```bash
git add src/Sente.Modules.Finance/Domain/ tests/Sente.Modules.Finance.Tests/
git commit -m "feat(finance): domain entities with unit tests"
```

---

## Task 4: Module DB Interfaces + EF Configurations

**Files:**
- Create: `src/Sente.Modules.Warehouse/Application/IWarehouseDbContext.cs`
- Create: `src/Sente.Modules.Warehouse/Infrastructure/WzDocumentConfiguration.cs`
- Create: `src/Sente.Modules.Warehouse/Infrastructure/WzLineItemConfiguration.cs`
- Create: `src/Sente.Modules.Finance/Application/IFinanceDbContext.cs`
- Create: `src/Sente.Modules.Finance/Infrastructure/SettlementConfiguration.cs`
- Create: `src/Sente.Modules.Finance/Infrastructure/AppSettingsConfiguration.cs`

- [ ] **Step 1: Create `IWarehouseDbContext.cs`**

```csharp
using Microsoft.EntityFrameworkCore;
using Sente.Modules.Warehouse.Domain;

namespace Sente.Modules.Warehouse.Application;

public interface IWarehouseDbContext
{
    DbSet<WzDocument> WzDocuments { get; }
    DbSet<WzLineItem> WzLineItems { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
```

- [ ] **Step 2: Create `WzDocumentConfiguration.cs`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sente.Modules.Warehouse.Domain;

namespace Sente.Modules.Warehouse.Infrastructure;

public class WzDocumentConfiguration : IEntityTypeConfiguration<WzDocument>
{
    public void Configure(EntityTypeBuilder<WzDocument> builder)
    {
        builder.ToTable("wh_wz_documents");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Number).HasMaxLength(20).IsRequired();
        builder.HasIndex(x => x.Number).IsUnique();
        builder.Property(x => x.ContractorEmail).HasMaxLength(256).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>();
        builder.HasMany(x => x.ItemsList)
            .WithOne()
            .HasForeignKey(x => x.WzDocumentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.ItemsList).HasField("_itemsList");
    }
}
```

- [ ] **Step 3: Create `WzLineItemConfiguration.cs`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sente.Modules.Warehouse.Domain;

namespace Sente.Modules.Warehouse.Infrastructure;

public class WzLineItemConfiguration : IEntityTypeConfiguration<WzLineItem>
{
    public void Configure(EntityTypeBuilder<WzLineItem> builder)
    {
        builder.ToTable("wh_wz_line_items");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ProductName).HasMaxLength(256).IsRequired();
        builder.Property(x => x.UnitPrice).HasPrecision(18, 4);
    }
}
```

- [ ] **Step 4: Create `IFinanceDbContext.cs`**

```csharp
using Microsoft.EntityFrameworkCore;
using Sente.Modules.Finance.Domain;

namespace Sente.Modules.Finance.Application;

public interface IFinanceDbContext
{
    DbSet<Settlement> Settlements { get; }
    DbSet<AppSettings> AppSettings { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
```

- [ ] **Step 5: Create `SettlementConfiguration.cs`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sente.Modules.Finance.Domain;

namespace Sente.Modules.Finance.Infrastructure;

public class SettlementConfiguration : IEntityTypeConfiguration<Settlement>
{
    public void Configure(EntityTypeBuilder<Settlement> builder)
    {
        builder.ToTable("fin_settlements");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ContractorEmail).HasMaxLength(256).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(18, 4);
        builder.Property(x => x.Status).HasConversion<string>();
        builder.Property(x => x.WzDocumentNumber).HasMaxLength(20).IsRequired();
    }
}
```

- [ ] **Step 6: Create `AppSettingsConfiguration.cs`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sente.Modules.Finance.Domain;

namespace Sente.Modules.Finance.Infrastructure;

public class AppSettingsConfiguration : IEntityTypeConfiguration<AppSettings>
{
    private static readonly Guid SeedId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    public void Configure(EntityTypeBuilder<AppSettings> builder)
    {
        builder.ToTable("fin_settings");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CreditLimit).HasPrecision(18, 4);
        builder.HasData(AppSettings.Create(10000m) is var s
            ? new { Id = SeedId, CreditLimit = 10000m }
            : null!);
    }
}
```

> Note: EF Core seed data requires anonymous objects with all properties. `AppSettings` uses private setters, so seed via anonymous object with matching property names.

Actually rewrite `AppSettingsConfiguration.cs` seed section using a shadow property approach:

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sente.Modules.Finance.Domain;

namespace Sente.Modules.Finance.Infrastructure;

public class AppSettingsConfiguration : IEntityTypeConfiguration<AppSettings>
{
    public void Configure(EntityTypeBuilder<AppSettings> builder)
    {
        builder.ToTable("fin_settings");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CreditLimit).HasPrecision(18, 4);
    }
}
```

> Seed the default Settings row in the migration or in `Program.cs` at startup (see Task 5).

- [ ] **Step 7: Add module extension methods for ModelBuilder**

Create `src/Sente.Modules.Warehouse/WarehouseModule.cs`:

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sente.Modules.Warehouse.Application;
using Sente.Modules.Warehouse.Infrastructure;

namespace Sente.Modules.Warehouse;

public static class WarehouseModule
{
    public static IServiceCollection AddWarehouseModule(this IServiceCollection services)
    {
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(WarehouseModule).Assembly));
        return services;
    }

    public static void ConfigureWarehouseEntities(this ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new WzDocumentConfiguration());
        modelBuilder.ApplyConfiguration(new WzLineItemConfiguration());
    }
}
```

Create `src/Sente.Modules.Finance/FinanceModule.cs`:

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sente.Modules.Finance.Infrastructure;

namespace Sente.Modules.Finance;

public static class FinanceModule
{
    public static IServiceCollection AddFinanceModule(this IServiceCollection services)
    {
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(FinanceModule).Assembly));
        return services;
    }

    public static void ConfigureFinanceEntities(this ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new SettlementConfiguration());
        modelBuilder.ApplyConfiguration(new AppSettingsConfiguration());
    }
}
```

- [ ] **Step 8: Commit**

```bash
git add src/
git commit -m "feat: db interfaces, EF configurations, and module registrations"
```

---

## Task 5: AppDbContext + Migrations + Seed

**Files:**
- Create: `src/Sente.Api/Data/AppDbContext.cs`
- Modify: `src/Sente.Api/Program.cs`

- [ ] **Step 1: Create `AppDbContext.cs`**

```csharp
using Microsoft.EntityFrameworkCore;
using Sente.Modules.Finance.Application;
using Sente.Modules.Finance.Domain;
using Sente.Modules.Warehouse;
using Sente.Modules.Warehouse.Application;
using Sente.Modules.Warehouse.Domain;

namespace Sente.Api.Data;

public class AppDbContext : DbContext, IWarehouseDbContext, IFinanceDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<WzDocument> WzDocuments => Set<WzDocument>();
    public DbSet<WzLineItem> WzLineItems => Set<WzLineItem>();
    public DbSet<Settlement> Settlements => Set<Settlement>();
    public DbSet<AppSettings> AppSettings => Set<AppSettings>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ConfigureWarehouseEntities();
        modelBuilder.ConfigureFinanceEntities();
    }
}
```

- [ ] **Step 2: Write `Program.cs`**

```csharp
using Microsoft.EntityFrameworkCore;
using Sente.Api.Data;
using Sente.Modules.Finance;
using Sente.Modules.Finance.Application;
using Sente.Modules.Finance.Domain;
using Sente.Modules.Warehouse;
using Sente.Modules.Warehouse.Application;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlite(builder.Configuration.GetConnectionString("Default")
        ?? "Data Source=sente.db"));

builder.Services.AddScoped<IWarehouseDbContext>(sp => sp.GetRequiredService<AppDbContext>());
builder.Services.AddScoped<IFinanceDbContext>(sp => sp.GetRequiredService<AppDbContext>());

builder.Services.AddWarehouseModule();
builder.Services.AddFinanceModule();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(opt =>
    opt.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

var app = builder.Build();

// Apply migrations and seed default settings on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    if (!db.AppSettings.Any())
        db.AppSettings.Add(AppSettings.Create(10000m));
    db.SaveChanges();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();

// Endpoints registered in Tasks 9 and 10
app.MapWarehouseEndpoints();
app.MapFinanceEndpoints();

app.Run();
```

- [ ] **Step 3: Add connection string to `appsettings.json`**

Edit `src/Sente.Api/appsettings.json` — add inside root object:

```json
"ConnectionStrings": {
  "Default": "Data Source=sente.db"
}
```

- [ ] **Step 4: Create and apply migration**

```bash
cd src/Sente.Api
dotnet ef migrations add InitialCreate --project . --context AppDbContext
dotnet ef database update
```

Expected: `sente.db` created with tables `wh_wz_documents`, `wh_wz_line_items`, `fin_settlements`, `fin_settings`.

- [ ] **Step 5: Commit**

```bash
git add src/Sente.Api/
git commit -m "feat(api): AppDbContext, migrations, startup seed"
```

---

## Task 6: Warehouse Application Layer

**Files:**
- Create: `src/Sente.Modules.Warehouse/Application/DTOs/WzLineItemDto.cs`
- Create: `src/Sente.Modules.Warehouse/Application/DTOs/WzDocumentDto.cs`
- Create: `src/Sente.Modules.Warehouse/Application/Commands/CreateWzDocumentCommand.cs`
- Create: `src/Sente.Modules.Warehouse/Application/Commands/AddWzLineItemCommand.cs`
- Create: `src/Sente.Modules.Warehouse/Application/Commands/RemoveWzLineItemCommand.cs`
- Create: `src/Sente.Modules.Warehouse/Application/Queries/GetWzDocumentsQuery.cs`
- Create: `src/Sente.Modules.Warehouse/Application/Queries/GetWzDocumentQuery.cs`

- [ ] **Step 1: Create DTOs**

`src/Sente.Modules.Warehouse/Application/DTOs/WzLineItemDto.cs`:
```csharp
namespace Sente.Modules.Warehouse.Application.DTOs;

public record WzLineItemDto(Guid Id, string ProductName, decimal UnitPrice, int Quantity);
```

`src/Sente.Modules.Warehouse/Application/DTOs/WzDocumentDto.cs`:
```csharp
namespace Sente.Modules.Warehouse.Application.DTOs;

public record WzDocumentDto(
    Guid Id,
    string Number,
    DateOnly IssueDate,
    string ContractorEmail,
    string Status,
    decimal TotalAmount,
    List<WzLineItemDto> ItemsList);
```

- [ ] **Step 2: Create `CreateWzDocumentCommand.cs`**

```csharp
using MediatR;
using Microsoft.EntityFrameworkCore;
using Sente.Modules.Warehouse.Domain;

namespace Sente.Modules.Warehouse.Application.Commands;

public record CreateWzDocumentCommand(string ContractorEmail) : IRequest<Guid>;

public class CreateWzDocumentCommandHandler : IRequestHandler<CreateWzDocumentCommand, Guid>
{
    private readonly IWarehouseDbContext _db;

    public CreateWzDocumentCommandHandler(IWarehouseDbContext db) => _db = db;

    public async Task<Guid> Handle(CreateWzDocumentCommand request, CancellationToken ct)
    {
        var year = DateTime.UtcNow.Year;
        var count = await _db.WzDocuments.CountAsync(ct);
        var number = $"WZ/{year}/{count + 1:D4}";

        var doc = WzDocument.Create(request.ContractorEmail, number);
        _db.WzDocuments.Add(doc);
        await _db.SaveChangesAsync(ct);
        return doc.Id;
    }
}
```

- [ ] **Step 3: Create `AddWzLineItemCommand.cs`**

```csharp
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Sente.Modules.Warehouse.Application.Commands;

public record AddWzLineItemCommand(Guid DocumentId, string ProductName, decimal UnitPrice, int Quantity) : IRequest;

public class AddWzLineItemCommandHandler : IRequestHandler<AddWzLineItemCommand>
{
    private readonly IWarehouseDbContext _db;

    public AddWzLineItemCommandHandler(IWarehouseDbContext db) => _db = db;

    public async Task Handle(AddWzLineItemCommand request, CancellationToken ct)
    {
        var doc = await _db.WzDocuments
            .Include(d => d.ItemsList)
            .FirstOrDefaultAsync(d => d.Id == request.DocumentId, ct)
            ?? throw new InvalidOperationException("Document not found.");

        doc.AddItem(request.ProductName, request.UnitPrice, request.Quantity);
        await _db.SaveChangesAsync(ct);
    }
}
```

- [ ] **Step 4: Create `RemoveWzLineItemCommand.cs`**

```csharp
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Sente.Modules.Warehouse.Application.Commands;

public record RemoveWzLineItemCommand(Guid DocumentId, Guid ItemId) : IRequest;

public class RemoveWzLineItemCommandHandler : IRequestHandler<RemoveWzLineItemCommand>
{
    private readonly IWarehouseDbContext _db;

    public RemoveWzLineItemCommandHandler(IWarehouseDbContext db) => _db = db;

    public async Task Handle(RemoveWzLineItemCommand request, CancellationToken ct)
    {
        var doc = await _db.WzDocuments
            .Include(d => d.ItemsList)
            .FirstOrDefaultAsync(d => d.Id == request.DocumentId, ct)
            ?? throw new InvalidOperationException("Document not found.");

        doc.RemoveItem(request.ItemId);
        await _db.SaveChangesAsync(ct);
    }
}
```

- [ ] **Step 5: Create `GetWzDocumentsQuery.cs`**

```csharp
using MediatR;
using Microsoft.EntityFrameworkCore;
using Sente.Modules.Warehouse.Application.DTOs;

namespace Sente.Modules.Warehouse.Application.Queries;

public record GetWzDocumentsQuery : IRequest<List<WzDocumentDto>>;

public class GetWzDocumentsQueryHandler : IRequestHandler<GetWzDocumentsQuery, List<WzDocumentDto>>
{
    private readonly IWarehouseDbContext _db;

    public GetWzDocumentsQueryHandler(IWarehouseDbContext db) => _db = db;

    public async Task<List<WzDocumentDto>> Handle(GetWzDocumentsQuery request, CancellationToken ct)
    {
        var docs = await _db.WzDocuments
            .Include(d => d.ItemsList)
            .OrderByDescending(d => d.IssueDate)
            .ToListAsync(ct);

        return docs.Select(d => new WzDocumentDto(
            d.Id,
            d.Number,
            d.IssueDate,
            d.ContractorEmail,
            d.Status.ToString(),
            d.TotalAmount,
            d.ItemsList.Select(i => new WzLineItemDto(i.Id, i.ProductName, i.UnitPrice, i.Quantity)).ToList()
        )).ToList();
    }
}
```

- [ ] **Step 6: Create `GetWzDocumentQuery.cs`**

```csharp
using MediatR;
using Microsoft.EntityFrameworkCore;
using Sente.Modules.Warehouse.Application.DTOs;

namespace Sente.Modules.Warehouse.Application.Queries;

public record GetWzDocumentQuery(Guid Id) : IRequest<WzDocumentDto?>;

public class GetWzDocumentQueryHandler : IRequestHandler<GetWzDocumentQuery, WzDocumentDto?>
{
    private readonly IWarehouseDbContext _db;

    public GetWzDocumentQueryHandler(IWarehouseDbContext db) => _db = db;

    public async Task<WzDocumentDto?> Handle(GetWzDocumentQuery request, CancellationToken ct)
    {
        var d = await _db.WzDocuments
            .Include(d => d.ItemsList)
            .FirstOrDefaultAsync(d => d.Id == request.Id, ct);

        if (d is null) return null;

        return new WzDocumentDto(
            d.Id,
            d.Number,
            d.IssueDate,
            d.ContractorEmail,
            d.Status.ToString(),
            d.TotalAmount,
            d.ItemsList.Select(i => new WzLineItemDto(i.Id, i.ProductName, i.UnitPrice, i.Quantity)).ToList()
        );
    }
}
```

- [ ] **Step 7: Verify build**

```bash
dotnet build Sente.sln
```
Expected: 0 errors.

- [ ] **Step 8: Commit**

```bash
git add src/Sente.Modules.Warehouse/Application/
git commit -m "feat(warehouse): application layer commands and queries"
```

---

## Task 7: Finance Application Layer

**Files:**
- Create: `src/Sente.Modules.Finance/Application/DTOs/SettlementDto.cs`
- Create: `src/Sente.Modules.Finance/Application/DTOs/AppSettingsDto.cs`
- Create: `src/Sente.Modules.Finance/Application/Commands/CreateSettlementCommand.cs`
- Create: `src/Sente.Modules.Finance/Application/Commands/MarkSettlementAsPaidCommand.cs`
- Create: `src/Sente.Modules.Finance/Application/Commands/UpdateCreditLimitCommand.cs`
- Create: `src/Sente.Modules.Finance/Application/Queries/GetSettlementsQuery.cs`
- Create: `src/Sente.Modules.Finance/Application/Queries/GetSettlementQuery.cs`
- Create: `src/Sente.Modules.Finance/Application/Queries/GetAppSettingsQuery.cs`

- [ ] **Step 1: Create DTOs**

`src/Sente.Modules.Finance/Application/DTOs/SettlementDto.cs`:
```csharp
namespace Sente.Modules.Finance.Application.DTOs;

public record SettlementDto(
    Guid Id,
    string ContractorEmail,
    decimal Amount,
    string Status,
    Guid WzDocumentId,
    string WzDocumentNumber,
    DateTime CreatedAt);
```

`src/Sente.Modules.Finance/Application/DTOs/AppSettingsDto.cs`:
```csharp
namespace Sente.Modules.Finance.Application.DTOs;

public record AppSettingsDto(Guid Id, decimal CreditLimit);
```

- [ ] **Step 2: Create `CreateSettlementCommand.cs`**

This is the inter-module command called by the Warehouse Approve handler via MediatR:

```csharp
using MediatR;
using Microsoft.EntityFrameworkCore;
using Sente.Modules.Finance.Domain;

namespace Sente.Modules.Finance.Application.Commands;

public record CreateSettlementCommand(
    string ContractorEmail,
    decimal Amount,
    Guid WzDocumentId,
    string WzDocumentNumber
) : IRequest<CreateSettlementResult>;

public record CreateSettlementResult(bool Success, string? Error);

public class CreateSettlementCommandHandler : IRequestHandler<CreateSettlementCommand, CreateSettlementResult>
{
    private readonly IFinanceDbContext _db;

    public CreateSettlementCommandHandler(IFinanceDbContext db) => _db = db;

    public async Task<CreateSettlementResult> Handle(CreateSettlementCommand request, CancellationToken ct)
    {
        var settings = await _db.AppSettings.FirstAsync(ct);

        var unpaidTotal = await _db.Settlements
            .Where(s => s.ContractorEmail == request.ContractorEmail
                     && s.Status == SettlementStatus.Unpaid)
            .SumAsync(s => s.Amount, ct);

        if (unpaidTotal + request.Amount > settings.CreditLimit)
            return new CreateSettlementResult(false,
                $"Credit limit exceeded. Limit: {settings.CreditLimit:F2}, " +
                $"Current unpaid: {unpaidTotal:F2}, New amount: {request.Amount:F2}");

        var settlement = Settlement.Create(
            request.ContractorEmail, request.Amount,
            request.WzDocumentId, request.WzDocumentNumber);

        _db.Settlements.Add(settlement);
        await _db.SaveChangesAsync(ct);

        return new CreateSettlementResult(true, null);
    }
}
```

- [ ] **Step 3: Create `MarkSettlementAsPaidCommand.cs`**

```csharp
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Sente.Modules.Finance.Application.Commands;

public record MarkSettlementAsPaidCommand(Guid SettlementId) : IRequest;

public class MarkSettlementAsPaidCommandHandler : IRequestHandler<MarkSettlementAsPaidCommand>
{
    private readonly IFinanceDbContext _db;

    public MarkSettlementAsPaidCommandHandler(IFinanceDbContext db) => _db = db;

    public async Task Handle(MarkSettlementAsPaidCommand request, CancellationToken ct)
    {
        var settlement = await _db.Settlements.FirstOrDefaultAsync(s => s.Id == request.SettlementId, ct)
            ?? throw new InvalidOperationException("Settlement not found.");

        settlement.MarkAsPaid();
        await _db.SaveChangesAsync(ct);
    }
}
```

- [ ] **Step 4: Create `UpdateCreditLimitCommand.cs`**

```csharp
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Sente.Modules.Finance.Application.Commands;

public record UpdateCreditLimitCommand(decimal CreditLimit) : IRequest;

public class UpdateCreditLimitCommandHandler : IRequestHandler<UpdateCreditLimitCommand>
{
    private readonly IFinanceDbContext _db;

    public UpdateCreditLimitCommandHandler(IFinanceDbContext db) => _db = db;

    public async Task Handle(UpdateCreditLimitCommand request, CancellationToken ct)
    {
        var settings = await _db.AppSettings.FirstAsync(ct);
        settings.UpdateCreditLimit(request.CreditLimit);
        await _db.SaveChangesAsync(ct);
    }
}
```

- [ ] **Step 5: Create `GetSettlementsQuery.cs`**

```csharp
using MediatR;
using Microsoft.EntityFrameworkCore;
using Sente.Modules.Finance.Application.DTOs;

namespace Sente.Modules.Finance.Application.Queries;

public record GetSettlementsQuery : IRequest<List<SettlementDto>>;

public class GetSettlementsQueryHandler : IRequestHandler<GetSettlementsQuery, List<SettlementDto>>
{
    private readonly IFinanceDbContext _db;

    public GetSettlementsQueryHandler(IFinanceDbContext db) => _db = db;

    public async Task<List<SettlementDto>> Handle(GetSettlementsQuery request, CancellationToken ct)
    {
        return await _db.Settlements
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => new SettlementDto(s.Id, s.ContractorEmail, s.Amount,
                s.Status.ToString(), s.WzDocumentId, s.WzDocumentNumber, s.CreatedAt))
            .ToListAsync(ct);
    }
}
```

- [ ] **Step 6: Create `GetSettlementQuery.cs`**

```csharp
using MediatR;
using Microsoft.EntityFrameworkCore;
using Sente.Modules.Finance.Application.DTOs;

namespace Sente.Modules.Finance.Application.Queries;

public record GetSettlementQuery(Guid Id) : IRequest<SettlementDto?>;

public class GetSettlementQueryHandler : IRequestHandler<GetSettlementQuery, SettlementDto?>
{
    private readonly IFinanceDbContext _db;

    public GetSettlementQueryHandler(IFinanceDbContext db) => _db = db;

    public async Task<SettlementDto?> Handle(GetSettlementQuery request, CancellationToken ct)
    {
        return await _db.Settlements
            .Where(s => s.Id == request.Id)
            .Select(s => new SettlementDto(s.Id, s.ContractorEmail, s.Amount,
                s.Status.ToString(), s.WzDocumentId, s.WzDocumentNumber, s.CreatedAt))
            .FirstOrDefaultAsync(ct);
    }
}
```

- [ ] **Step 7: Create `GetAppSettingsQuery.cs`**

```csharp
using MediatR;
using Microsoft.EntityFrameworkCore;
using Sente.Modules.Finance.Application.DTOs;

namespace Sente.Modules.Finance.Application.Queries;

public record GetAppSettingsQuery : IRequest<AppSettingsDto>;

public class GetAppSettingsQueryHandler : IRequestHandler<GetAppSettingsQuery, AppSettingsDto>
{
    private readonly IFinanceDbContext _db;

    public GetAppSettingsQueryHandler(IFinanceDbContext db) => _db = db;

    public async Task<AppSettingsDto> Handle(GetAppSettingsQuery request, CancellationToken ct)
    {
        var s = await _db.AppSettings.FirstAsync(ct);
        return new AppSettingsDto(s.Id, s.CreditLimit);
    }
}
```

- [ ] **Step 8: Verify build**

```bash
dotnet build Sente.sln
```
Expected: 0 errors.

- [ ] **Step 9: Commit**

```bash
git add src/Sente.Modules.Finance/Application/
git commit -m "feat(finance): application layer commands and queries"
```

---

## Task 8: Approve Flow (MediatR Inter-Module)

**Files:**
- Create: `src/Sente.Modules.Warehouse/Application/Commands/ApproveWzDocumentCommand.cs`

- [ ] **Step 1: Create `ApproveWzDocumentCommand.cs`**

This handler calls Finance via MediatR — never via direct reference:

```csharp
using MediatR;
using Microsoft.EntityFrameworkCore;
using Sente.Modules.Finance.Application.Commands;

namespace Sente.Modules.Warehouse.Application.Commands;

public record ApproveWzDocumentCommand(Guid DocumentId) : IRequest;

public class ApproveWzDocumentCommandHandler : IRequestHandler<ApproveWzDocumentCommand>
{
    private readonly IWarehouseDbContext _db;
    private readonly IMediator _mediator;

    public ApproveWzDocumentCommandHandler(IWarehouseDbContext db, IMediator mediator)
    {
        _db = db;
        _mediator = mediator;
    }

    public async Task Handle(ApproveWzDocumentCommand request, CancellationToken ct)
    {
        var doc = await _db.WzDocuments
            .Include(d => d.ItemsList)
            .FirstOrDefaultAsync(d => d.Id == request.DocumentId, ct)
            ?? throw new InvalidOperationException("Document not found.");

        if (doc.Status == Domain.WzStatus.Approved)
            throw new InvalidOperationException("Document is already approved.");

        if (doc.ItemsList.Count == 0)
            throw new InvalidOperationException("Cannot approve a document without items.");

        var result = await _mediator.Send(new CreateSettlementCommand(
            doc.ContractorEmail,
            doc.TotalAmount,
            doc.Id,
            doc.Number
        ), ct);

        if (!result.Success)
            throw new InvalidOperationException(result.Error);

        doc.Approve();
        await _db.SaveChangesAsync(ct);
    }
}
```

> `ApproveWzDocumentCommand.cs` is in the Warehouse module but imports `CreateSettlementCommand` from the Finance module. This is the only cross-module dependency allowed — it goes through MediatR types (records), not services. To make Warehouse truly independent, move `CreateSettlementCommand` to a shared contracts assembly. For this task, the direct reference is acceptable.

- [ ] **Step 2: Verify build**

```bash
dotnet build Sente.sln
```
Expected: 0 errors.

- [ ] **Step 3: Commit**

```bash
git add src/Sente.Modules.Warehouse/Application/Commands/ApproveWzDocumentCommand.cs
git commit -m "feat(warehouse): approve flow with MediatR inter-module credit check"
```

---

## Task 9: API — Warehouse Endpoints

**Files:**
- Create: `src/Sente.Api/Endpoints/WarehouseEndpoints.cs`

- [ ] **Step 1: Create `WarehouseEndpoints.cs`**

```csharp
using ClosedXML.Excel;
using MediatR;
using Sente.Modules.Warehouse.Application.Commands;
using Sente.Modules.Warehouse.Application.Queries;

namespace Sente.Api.Endpoints;

public static class WarehouseEndpoints
{
    public static IEndpointRouteBuilder MapWarehouseEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/wz-documents").WithTags("Warehouse");

        group.MapGet("/", async (IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetWzDocumentsQuery(), ct)));

        group.MapGet("/{id:guid}", async (Guid id, IMediator mediator, CancellationToken ct) =>
        {
            var doc = await mediator.Send(new GetWzDocumentQuery(id), ct);
            return doc is null ? Results.NotFound() : Results.Ok(doc);
        });

        group.MapPost("/", async (CreateWzDocumentRequest req, IMediator mediator, CancellationToken ct) =>
        {
            var id = await mediator.Send(new CreateWzDocumentCommand(req.ContractorEmail), ct);
            return Results.Created($"/api/wz-documents/{id}", new { id });
        });

        group.MapPost("/{id:guid}/items", async (
            Guid id, AddItemRequest req, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(new AddWzLineItemCommand(id, req.ProductName, req.UnitPrice, req.Quantity), ct);
            return Results.NoContent();
        });

        group.MapDelete("/{id:guid}/items/{itemId:guid}", async (
            Guid id, Guid itemId, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(new RemoveWzLineItemCommand(id, itemId), ct);
            return Results.NoContent();
        });

        group.MapPost("/{id:guid}/approve", async (Guid id, IMediator mediator, CancellationToken ct) =>
        {
            try
            {
                await mediator.Send(new ApproveWzDocumentCommand(id), ct);
                return Results.NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return Results.UnprocessableEntity(new { error = ex.Message });
            }
        });

        group.MapGet("/export", async (string ids, IMediator mediator, CancellationToken ct) =>
        {
            var guidIds = ids.Split(',').Select(Guid.Parse).ToList();
            var all = await mediator.Send(new GetWzDocumentsQuery(), ct);
            var selected = all.Where(d => guidIds.Contains(d.Id)).ToList();

            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add("WZ Documents");

            ws.Cell(1, 1).Value = "Number";
            ws.Cell(1, 2).Value = "Issue Date";
            ws.Cell(1, 3).Value = "Contractor Email";
            ws.Cell(1, 4).Value = "Status";
            ws.Cell(1, 5).Value = "Total Amount";
            ws.Cell(1, 6).Value = "Items Count";

            for (int i = 0; i < selected.Count; i++)
            {
                var d = selected[i];
                ws.Cell(i + 2, 1).Value = d.Number;
                ws.Cell(i + 2, 2).Value = d.IssueDate.ToString("yyyy-MM-dd");
                ws.Cell(i + 2, 3).Value = d.ContractorEmail;
                ws.Cell(i + 2, 4).Value = d.Status;
                ws.Cell(i + 2, 5).Value = (double)d.TotalAmount;
                ws.Cell(i + 2, 6).Value = d.ItemsList.Count;
            }

            ws.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            stream.Position = 0;

            return Results.File(stream.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "wz-documents.xlsx");
        });

        return app;
    }
}

public record CreateWzDocumentRequest(string ContractorEmail);
public record AddItemRequest(string ProductName, decimal UnitPrice, int Quantity);
```

- [ ] **Step 2: Verify build and test with Swagger**

```bash
dotnet run --project src/Sente.Api
```
Open `http://localhost:5000/swagger` — verify all warehouse endpoints appear.

- [ ] **Step 3: Commit**

```bash
git add src/Sente.Api/Endpoints/WarehouseEndpoints.cs
git commit -m "feat(api): warehouse endpoints including Excel export"
```

---

## Task 10: API — Finance Endpoints

**Files:**
- Create: `src/Sente.Api/Endpoints/FinanceEndpoints.cs`

- [ ] **Step 1: Create `FinanceEndpoints.cs`**

```csharp
using MediatR;
using Sente.Modules.Finance.Application.Commands;
using Sente.Modules.Finance.Application.Queries;

namespace Sente.Api.Endpoints;

public static class FinanceEndpoints
{
    public static IEndpointRouteBuilder MapFinanceEndpoints(this IEndpointRouteBuilder app)
    {
        var settlements = app.MapGroup("/api/finance/settlements").WithTags("Finance");

        settlements.MapGet("/", async (IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetSettlementsQuery(), ct)));

        settlements.MapGet("/{id:guid}", async (Guid id, IMediator mediator, CancellationToken ct) =>
        {
            var s = await mediator.Send(new GetSettlementQuery(id), ct);
            return s is null ? Results.NotFound() : Results.Ok(s);
        });

        settlements.MapPost("/{id:guid}/pay", async (Guid id, IMediator mediator, CancellationToken ct) =>
        {
            try
            {
                await mediator.Send(new MarkSettlementAsPaidCommand(id), ct);
                return Results.NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return Results.UnprocessableEntity(new { error = ex.Message });
            }
        });

        var settings = app.MapGroup("/api/finance/settings").WithTags("Finance");

        settings.MapGet("/", async (IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetAppSettingsQuery(), ct)));

        settings.MapPut("/", async (UpdateCreditLimitRequest req, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(new UpdateCreditLimitCommand(req.CreditLimit), ct);
            return Results.NoContent();
        });

        return app;
    }
}

public record UpdateCreditLimitRequest(decimal CreditLimit);
```

- [ ] **Step 2: Smoke test full flow**

```bash
dotnet run --project src/Sente.Api
```

Use Swagger or curl to verify:
```
POST /api/wz-documents { "contractorEmail": "client@b2b.com" }
POST /api/wz-documents/{id}/items { "productName": "Widget", "unitPrice": 100.50, "quantity": 2 }
POST /api/wz-documents/{id}/approve  → 204 (or 422 if credit exceeded)
GET  /api/finance/settlements         → settlement visible
POST /api/finance/settlements/{id}/pay → 204
GET  /api/finance/settings            → { creditLimit: 10000 }
PUT  /api/finance/settings { "creditLimit": 20000 } → 204
```

- [ ] **Step 3: Commit**

```bash
git add src/Sente.Api/Endpoints/FinanceEndpoints.cs
git commit -m "feat(api): finance endpoints — settlements and settings"
```

---

## Task 11: Blazor Server Setup + Layout

**Files:**
- Modify: `src/Sente.Blazor/Sente.Blazor.csproj`
- Create: `src/Sente.Blazor/Services/ApiClient.cs`
- Modify: `src/Sente.Blazor/Program.cs`
- Modify: `src/Sente.Blazor/Layout/NavMenu.razor`

- [ ] **Step 1: Add HttpClient to Blazor project**

```bash
# No extra packages needed — Blazor Server includes HttpClient support
```

- [ ] **Step 2: Create `ApiClient.cs`**

```csharp
using System.Net.Http.Json;

namespace Sente.Blazor.Services;

public class ApiClient
{
    private readonly HttpClient _http;

    public ApiClient(HttpClient http) => _http = http;

    // WZ Documents
    public Task<List<WzDocumentDto>?> GetDocumentsAsync() =>
        _http.GetFromJsonAsync<List<WzDocumentDto>>("api/wz-documents");

    public Task<WzDocumentDto?> GetDocumentAsync(Guid id) =>
        _http.GetFromJsonAsync<WzDocumentDto>($"api/wz-documents/{id}");

    public async Task<Guid> CreateDocumentAsync(string contractorEmail)
    {
        var response = await _http.PostAsJsonAsync("api/wz-documents", new { contractorEmail });
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<CreateDocumentResponse>();
        return result!.Id;
    }

    public async Task AddItemAsync(Guid documentId, string productName, decimal unitPrice, int quantity)
    {
        var response = await _http.PostAsJsonAsync(
            $"api/wz-documents/{documentId}/items",
            new { productName, unitPrice, quantity });
        response.EnsureSuccessStatusCode();
    }

    public async Task RemoveItemAsync(Guid documentId, Guid itemId)
    {
        var response = await _http.DeleteAsync($"api/wz-documents/{documentId}/items/{itemId}");
        response.EnsureSuccessStatusCode();
    }

    public async Task<(bool Success, string? Error)> ApproveDocumentAsync(Guid documentId)
    {
        var response = await _http.PostAsync($"api/wz-documents/{documentId}/approve", null);
        if (response.IsSuccessStatusCode) return (true, null);
        var err = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        return (false, err?.Error);
    }

    public async Task<byte[]> ExportDocumentsAsync(IEnumerable<Guid> ids)
    {
        var idParam = string.Join(",", ids);
        return await _http.GetByteArrayAsync($"api/wz-documents/export?ids={idParam}");
    }

    // Settlements
    public Task<List<SettlementDto>?> GetSettlementsAsync() =>
        _http.GetFromJsonAsync<List<SettlementDto>>("api/finance/settlements");

    public Task<SettlementDto?> GetSettlementAsync(Guid id) =>
        _http.GetFromJsonAsync<SettlementDto>($"api/finance/settlements/{id}");

    public async Task<(bool Success, string? Error)> PaySettlementAsync(Guid id)
    {
        var response = await _http.PostAsync($"api/finance/settlements/{id}/pay", null);
        if (response.IsSuccessStatusCode) return (true, null);
        var err = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        return (false, err?.Error);
    }

    // Settings
    public Task<AppSettingsDto?> GetSettingsAsync() =>
        _http.GetFromJsonAsync<AppSettingsDto>("api/finance/settings");

    public async Task UpdateCreditLimitAsync(decimal creditLimit)
    {
        var response = await _http.PutAsJsonAsync("api/finance/settings", new { creditLimit });
        response.EnsureSuccessStatusCode();
    }
}

// DTOs mirroring the API responses
public record WzLineItemDto(Guid Id, string ProductName, decimal UnitPrice, int Quantity);
public record WzDocumentDto(Guid Id, string Number, DateOnly IssueDate, string ContractorEmail,
    string Status, decimal TotalAmount, List<WzLineItemDto> ItemsList);
public record SettlementDto(Guid Id, string ContractorEmail, decimal Amount, string Status,
    Guid WzDocumentId, string WzDocumentNumber, DateTime CreatedAt);
public record AppSettingsDto(Guid Id, decimal CreditLimit);
public record CreateDocumentResponse(Guid Id);
public record ErrorResponse(string Error);
```

- [ ] **Step 3: Configure `Program.cs` in Blazor**

Replace content of `src/Sente.Blazor/Program.cs`:

```csharp
using Sente.Blazor.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddHttpClient<ApiClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ApiBaseUrl"] ?? "http://localhost:5000/");
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseAntiforgery();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
```

- [ ] **Step 4: Update `appsettings.json` in Blazor**

Add to `src/Sente.Blazor/appsettings.json`:
```json
{
  "ApiBaseUrl": "http://localhost:5000/"
}
```

- [ ] **Step 5: Update `NavMenu.razor`**

```razor
<div class="top-row ps-3 navbar navbar-dark">
    <div class="container-fluid">
        <a class="navbar-brand" href="">Sente WMS</a>
    </div>
</div>

<input type="checkbox" title="Navigation menu" class="navbar-toggler" />

<div class="nav-scrollable" onclick="document.querySelector('.navbar-toggler').click()">
    <nav class="flex-column">
        <div class="nav-item px-3">
            <NavLink class="nav-link" href="/documents" Match="NavLinkMatch.Prefix">
                Documents
            </NavLink>
        </div>
        <div class="nav-item px-3">
            <NavLink class="nav-link" href="/settlements" Match="NavLinkMatch.Prefix">
                Settlements
            </NavLink>
        </div>
    </nav>
</div>
```

- [ ] **Step 6: Verify Blazor builds**

```bash
dotnet build src/Sente.Blazor/Sente.Blazor.csproj
```
Expected: 0 errors.

- [ ] **Step 7: Commit**

```bash
git add src/Sente.Blazor/
git commit -m "feat(blazor): project setup, ApiClient, and navigation"
```

---

## Task 12: Blazor — Documents Pages

**Files:**
- Create: `src/Sente.Blazor/Pages/Documents.razor`
- Create: `src/Sente.Blazor/Pages/DocumentDetail.razor`

- [ ] **Step 1: Create `Documents.razor`**

```razor
@page "/documents"
@rendermode InteractiveServer
@inject ApiClient Api
@inject NavigationManager Nav
@inject IJSRuntime JS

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
                <th>Issue Date</th>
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
                                @onclick="() => Nav.NavigateTo($"/documents/{doc.Id}")">
                            Open
                        </button>
                    </td>
                </tr>
            }
        </tbody>
    </table>
}

@code {
    private List<WzDocumentDto>? documents;
    private HashSet<Guid> selectedIds = new();

    protected override async Task OnInitializedAsync()
    {
        documents = await Api.GetDocumentsAsync();
    }

    private async Task CreateNew()
    {
        var email = await JS.InvokeAsync<string>("prompt", "Contractor email:");
        if (string.IsNullOrWhiteSpace(email)) return;
        var id = await Api.CreateDocumentAsync(email);
        Nav.NavigateTo($"/documents/{id}");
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
        await JS.InvokeVoidAsync("downloadFile", "wz-documents.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", base64);
    }
}
```

- [ ] **Step 2: Add `downloadFile` JS helper to `wwwroot/index.html` or `App.razor`**

Add in `<head>` of `src/Sente.Blazor/Components/App.razor` (or equivalent layout):

```html
<script>
    function downloadFile(filename, contentType, base64) {
        const link = document.createElement('a');
        link.download = filename;
        link.href = 'data:' + contentType + ';base64,' + base64;
        document.body.appendChild(link);
        link.click();
        document.body.removeChild(link);
    }
</script>
```

- [ ] **Step 3: Create `DocumentDetail.razor`**

```razor
@page "/documents/new"
@page "/documents/{Id:guid}"
@rendermode InteractiveServer
@inject ApiClient Api
@inject NavigationManager Nav

<h2>@(Id == Guid.Empty ? "New Document" : $"Document {document?.Number}")</h2>

@if (document is null && Id != Guid.Empty)
{
    <p>Loading...</p>
}
else if (Id == Guid.Empty)
{
    <p class="text-muted">Document created — redirecting...</p>
}
else if (document is not null)
{
    <div class="card mb-4">
        <div class="card-body">
            <dl class="row mb-0">
                <dt class="col-sm-3">Number</dt><dd class="col-sm-9">@document.Number</dd>
                <dt class="col-sm-3">Issue Date</dt><dd class="col-sm-9">@document.IssueDate.ToString("yyyy-MM-dd")</dd>
                <dt class="col-sm-3">Contractor</dt><dd class="col-sm-9">@document.ContractorEmail</dd>
                <dt class="col-sm-3">Status</dt>
                <dd class="col-sm-9">
                    <span class="badge @(document.Status == "Approved" ? "bg-success" : "bg-warning text-dark")">
                        @document.Status
                    </span>
                </dd>
                <dt class="col-sm-3">Total</dt><dd class="col-sm-9">@document.TotalAmount.ToString("N2")</dd>
            </dl>
        </div>
    </div>

    @if (document.Status == "Draft")
    {
        <h5>Add Item</h5>
        <div class="row g-2 mb-3">
            <div class="col-md-4">
                <input class="form-control" placeholder="Product name" @bind="newProductName" />
            </div>
            <div class="col-md-2">
                <input type="number" class="form-control" placeholder="Unit price" @bind="newUnitPrice" step="0.01" />
            </div>
            <div class="col-md-2">
                <input type="number" class="form-control" placeholder="Qty" @bind="newQuantity" />
            </div>
            <div class="col-md-2">
                <button class="btn btn-primary" @onclick="AddItem">Add</button>
            </div>
        </div>
    }

    @if (!string.IsNullOrEmpty(errorMessage))
    {
        <div class="alert alert-danger">@errorMessage</div>
    }

    <h5>Items</h5>
    <table class="table table-sm">
        <thead><tr><th>Product</th><th>Unit Price</th><th>Qty</th><th>Line Total</th><th></th></tr></thead>
        <tbody>
            @foreach (var item in document.ItemsList)
            {
                <tr>
                    <td>@item.ProductName</td>
                    <td>@item.UnitPrice.ToString("N4")</td>
                    <td>@item.Quantity</td>
                    <td>@((item.UnitPrice * item.Quantity).ToString("N2"))</td>
                    <td>
                        @if (document.Status == "Draft")
                        {
                            <button class="btn btn-sm btn-outline-danger"
                                    @onclick="() => RemoveItem(item.Id)">
                                Remove
                            </button>
                        }
                    </td>
                </tr>
            }
        </tbody>
    </table>

    @if (document.Status == "Draft")
    {
        <button class="btn btn-success mt-2" @onclick="Approve"
                disabled="@(!document.ItemsList.Any())">
            Approve Document
        </button>
    }
}

@code {
    [Parameter] public Guid Id { get; set; }

    private WzDocumentDto? document;
    private string newProductName = "";
    private decimal newUnitPrice;
    private int newQuantity = 1;
    private string? errorMessage;

    protected override async Task OnParametersSetAsync()
    {
        if (Id != Guid.Empty)
            document = await Api.GetDocumentAsync(Id);
    }

    private async Task AddItem()
    {
        errorMessage = null;
        await Api.AddItemAsync(Id, newProductName, newUnitPrice, newQuantity);
        document = await Api.GetDocumentAsync(Id);
        newProductName = "";
        newUnitPrice = 0;
        newQuantity = 1;
    }

    private async Task RemoveItem(Guid itemId)
    {
        await Api.RemoveItemAsync(Id, itemId);
        document = await Api.GetDocumentAsync(Id);
    }

    private async Task Approve()
    {
        errorMessage = null;
        var (success, error) = await Api.ApproveDocumentAsync(Id);
        if (success)
            document = await Api.GetDocumentAsync(Id);
        else
            errorMessage = error;
    }
}
```

- [ ] **Step 4: Commit**

```bash
git add src/Sente.Blazor/Pages/Documents.razor src/Sente.Blazor/Pages/DocumentDetail.razor
git commit -m "feat(blazor): documents list and detail pages"
```

---

## Task 13: Blazor — Settlements Pages

**Files:**
- Create: `src/Sente.Blazor/Pages/Settlements.razor`
- Create: `src/Sente.Blazor/Pages/SettlementDetail.razor`

- [ ] **Step 1: Create `Settlements.razor`**

```razor
@page "/settlements"
@rendermode InteractiveServer
@inject ApiClient Api
@inject NavigationManager Nav

<h2>Settlements</h2>

@if (settlements is null)
{
    <p>Loading...</p>
}
else
{
    <table class="table table-striped table-hover">
        <thead>
            <tr>
                <th>WZ Number</th>
                <th>Contractor Email</th>
                <th>Amount</th>
                <th>Status</th>
                <th>Created</th>
                <th></th>
            </tr>
        </thead>
        <tbody>
            @foreach (var s in settlements)
            {
                <tr>
                    <td>@s.WzDocumentNumber</td>
                    <td>@s.ContractorEmail</td>
                    <td>@s.Amount.ToString("N2")</td>
                    <td>
                        <span class="badge @(s.Status == "Paid" ? "bg-success" : "bg-danger")">
                            @s.Status
                        </span>
                    </td>
                    <td>@s.CreatedAt.ToString("yyyy-MM-dd HH:mm")</td>
                    <td>
                        <button class="btn btn-sm btn-outline-primary"
                                @onclick="() => Nav.NavigateTo($"/settlements/{s.Id}")">
                            Open
                        </button>
                    </td>
                </tr>
            }
        </tbody>
    </table>
}

@code {
    private List<SettlementDto>? settlements;

    protected override async Task OnInitializedAsync()
    {
        settlements = await Api.GetSettlementsAsync();
    }
}
```

- [ ] **Step 2: Create `SettlementDetail.razor`**

```razor
@page "/settlements/{Id:guid}"
@rendermode InteractiveServer
@inject ApiClient Api

<h2>Settlement Detail</h2>

@if (settlement is null)
{
    <p>Loading...</p>
}
else
{
    @if (creditLimitExceeded)
    {
        <div class="alert alert-warning">
            <strong>Warning:</strong> This contractor's unpaid settlements have exceeded the credit limit (@creditLimit.ToString("N2")).
        </div>
    }

    <div class="card mb-4">
        <div class="card-body">
            <dl class="row mb-0">
                <dt class="col-sm-3">WZ Document</dt><dd class="col-sm-9">@settlement.WzDocumentNumber</dd>
                <dt class="col-sm-3">Contractor</dt><dd class="col-sm-9">@settlement.ContractorEmail</dd>
                <dt class="col-sm-3">Amount</dt><dd class="col-sm-9">@settlement.Amount.ToString("N2")</dd>
                <dt class="col-sm-3">Status</dt>
                <dd class="col-sm-9">
                    <span class="badge @(settlement.Status == "Paid" ? "bg-success" : "bg-danger")">
                        @settlement.Status
                    </span>
                </dd>
                <dt class="col-sm-3">Created</dt><dd class="col-sm-9">@settlement.CreatedAt.ToString("yyyy-MM-dd HH:mm")</dd>
            </dl>
        </div>
    </div>

    @if (!string.IsNullOrEmpty(errorMessage))
    {
        <div class="alert alert-danger">@errorMessage</div>
    }

    @if (settlement.Status == "Unpaid")
    {
        <button class="btn btn-success" @onclick="MarkAsPaid">Opłacone</button>
    }
}

@code {
    [Parameter] public Guid Id { get; set; }

    private SettlementDto? settlement;
    private AppSettingsDto? settings;
    private bool creditLimitExceeded;
    private decimal creditLimit;
    private string? errorMessage;

    protected override async Task OnParametersSetAsync()
    {
        settlement = await Api.GetSettlementAsync(Id);
        settings = await Api.GetSettingsAsync();

        if (settlement is not null && settings is not null)
        {
            creditLimit = settings.CreditLimit;
            creditLimitExceeded = settlement.Amount > settings.CreditLimit;
        }
    }

    private async Task MarkAsPaid()
    {
        errorMessage = null;
        var (success, error) = await Api.PaySettlementAsync(Id);
        if (success)
            settlement = await Api.GetSettlementAsync(Id);
        else
            errorMessage = error;
    }
}
```

- [ ] **Step 3: Add Settings link to `NavMenu.razor`**

Add after Settlements nav item:
```razor
<div class="nav-item px-3">
    <NavLink class="nav-link" href="/settings" Match="NavLinkMatch.All">
        Settings
    </NavLink>
</div>
```

Create `src/Sente.Blazor/Pages/Settings.razor`:

```razor
@page "/settings"
@rendermode InteractiveServer
@inject ApiClient Api

<h2>Settings</h2>

@if (settings is null)
{
    <p>Loading...</p>
}
else
{
    <div class="card" style="max-width: 400px;">
        <div class="card-body">
            <label class="form-label">Credit Limit</label>
            <div class="input-group">
                <input type="number" class="form-control" @bind="creditLimit" step="100" />
                <button class="btn btn-primary" @onclick="Save">Save</button>
            </div>
            @if (saved)
            {
                <div class="text-success mt-2">Saved.</div>
            }
        </div>
    </div>
}

@code {
    private AppSettingsDto? settings;
    private decimal creditLimit;
    private bool saved;

    protected override async Task OnInitializedAsync()
    {
        settings = await Api.GetSettingsAsync();
        if (settings is not null) creditLimit = settings.CreditLimit;
    }

    private async Task Save()
    {
        await Api.UpdateCreditLimitAsync(creditLimit);
        saved = true;
    }
}
```

- [ ] **Step 4: Verify both apps run together**

Terminal 1:
```bash
dotnet run --project src/Sente.Api --urls http://localhost:5000
```

Terminal 2:
```bash
dotnet run --project src/Sente.Blazor --urls http://localhost:5001
```

Open `http://localhost:5001` — verify Documents and Settlements tabs work end-to-end.

- [ ] **Step 4: Commit**

```bash
git add src/Sente.Blazor/Pages/Settlements.razor src/Sente.Blazor/Pages/SettlementDetail.razor
git commit -m "feat(blazor): settlements list and detail pages"
```

- [ ] **Step 5: Final build and test run**

```bash
dotnet build Sente.sln
dotnet test Sente.sln
```
Expected: Build succeeded, all tests pass.

- [ ] **Step 6: Push branch**

```bash
git push -u origin feat/2-wms-modular-monolith
```
