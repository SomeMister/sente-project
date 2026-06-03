using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Sente.Modules.Finance.Application;
using Sente.Modules.Finance.Application.EventHandlers;
using Sente.Modules.Finance.Domain;
using Sente.SharedKernel.Events;

namespace Sente.Modules.Finance.Tests;

public class WzDocumentApprovedEventHandlerTests
{
    private static TestFinanceDbContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<TestFinanceDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new TestFinanceDbContext(options);
    }

    private static WzDocumentApprovedEvent MakeEvent(
        string email = "contractor@example.com",
        decimal amount = 1000m) =>
        new(Guid.NewGuid(), email, amount, "WZ/2026/0001");

    [Fact]
    public async Task Handle_NoAppSettings_ThrowsInvalidOperationException()
    {
        await using var db = CreateContext(nameof(Handle_NoAppSettings_ThrowsInvalidOperationException));
        var handler = new WzDocumentApprovedEventHandler(db);

        var act = () => handler.Handle(MakeEvent(), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*settings*");
    }

    [Fact]
    public async Task Handle_AmountWithinLimit_Succeeds()
    {
        await using var db = CreateContext(nameof(Handle_AmountWithinLimit_Succeeds));
        db.AppSettings.Add(AppSettings.Create(10_000m));
        await db.SaveChangesAsync();
        var handler = new WzDocumentApprovedEventHandler(db);

        var act = () => handler.Handle(MakeEvent(amount: 5_000m), CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Handle_AmountExactlyAtLimit_Succeeds()
    {
        await using var db = CreateContext(nameof(Handle_AmountExactlyAtLimit_Succeeds));
        db.AppSettings.Add(AppSettings.Create(10_000m));
        await db.SaveChangesAsync();
        var handler = new WzDocumentApprovedEventHandler(db);

        var act = () => handler.Handle(MakeEvent(amount: 10_000m), CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Handle_AmountExceedsLimit_ThrowsWithMessage()
    {
        await using var db = CreateContext(nameof(Handle_AmountExceedsLimit_ThrowsWithMessage));
        db.AppSettings.Add(AppSettings.Create(10_000m));
        await db.SaveChangesAsync();
        var handler = new WzDocumentApprovedEventHandler(db);

        var act = () => handler.Handle(MakeEvent(amount: 10_000.01m), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Credit limit exceeded*");
    }

    [Fact]
    public async Task Handle_ExistingUnpaidPlusNewExceedsLimit_Throws()
    {
        await using var db = CreateContext(nameof(Handle_ExistingUnpaidPlusNewExceedsLimit_Throws));
        db.AppSettings.Add(AppSettings.Create(10_000m));
        db.Settlements.Add(Settlement.Create("contractor@example.com", 8_000m, Guid.NewGuid(), "WZ/2026/0001"));
        await db.SaveChangesAsync();
        var handler = new WzDocumentApprovedEventHandler(db);

        var act = () => handler.Handle(MakeEvent(amount: 2_001m), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Credit limit exceeded*");
    }

    [Fact]
    public async Task Handle_ExistingUnpaidPlusNewExactlyAtLimit_Succeeds()
    {
        await using var db = CreateContext(nameof(Handle_ExistingUnpaidPlusNewExactlyAtLimit_Succeeds));
        db.AppSettings.Add(AppSettings.Create(10_000m));
        db.Settlements.Add(Settlement.Create("contractor@example.com", 8_000m, Guid.NewGuid(), "WZ/2026/0001"));
        await db.SaveChangesAsync();
        var handler = new WzDocumentApprovedEventHandler(db);

        var act = () => handler.Handle(MakeEvent(amount: 2_000m), CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Handle_PaidSettlementsNotCountedTowardLimit_Succeeds()
    {
        await using var db = CreateContext(nameof(Handle_PaidSettlementsNotCountedTowardLimit_Succeeds));
        db.AppSettings.Add(AppSettings.Create(10_000m));
        var paid = Settlement.Create("contractor@example.com", 9_000m, Guid.NewGuid(), "WZ/2026/0001");
        paid.MarkAsPaid();
        db.Settlements.Add(paid);
        await db.SaveChangesAsync();
        var handler = new WzDocumentApprovedEventHandler(db);

        var act = () => handler.Handle(MakeEvent(amount: 10_000m), CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Handle_OtherContractorUnpaidNotCounted_Succeeds()
    {
        await using var db = CreateContext(nameof(Handle_OtherContractorUnpaidNotCounted_Succeeds));
        db.AppSettings.Add(AppSettings.Create(10_000m));
        db.Settlements.Add(Settlement.Create("other@example.com", 9_000m, Guid.NewGuid(), "WZ/2026/0002"));
        await db.SaveChangesAsync();
        var handler = new WzDocumentApprovedEventHandler(db);

        var act = () => handler.Handle(MakeEvent(email: "contractor@example.com", amount: 10_000m), CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Handle_Success_SettlementAddedToChangeTracker()
    {
        // Handler participates in ApproveWzDocumentCommand's unit of work — no SaveChangesAsync inside.
        // SaveChangesAsync below simulates the outer handler's save.
        await using var db = CreateContext(nameof(Handle_Success_SettlementAddedToChangeTracker));
        db.AppSettings.Add(AppSettings.Create(10_000m));
        await db.SaveChangesAsync();
        var handler = new WzDocumentApprovedEventHandler(db);

        await handler.Handle(MakeEvent(email: "contractor@example.com", amount: 500m), CancellationToken.None);
        await db.SaveChangesAsync();

        db.Settlements.Should().HaveCount(1);
        db.Settlements.First().ContractorEmail.Should().Be("contractor@example.com");
        db.Settlements.First().Amount.Should().Be(500m);
    }
}
