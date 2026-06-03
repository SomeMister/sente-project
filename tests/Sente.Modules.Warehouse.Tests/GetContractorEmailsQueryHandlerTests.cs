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
