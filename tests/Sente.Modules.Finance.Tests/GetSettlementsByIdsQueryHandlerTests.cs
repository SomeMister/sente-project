using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Sente.Modules.Finance.Application.Queries;
using Sente.Modules.Finance.Domain;

namespace Sente.Modules.Finance.Tests;

public class GetSettlementsByIdsQueryHandlerTests
{
    private static TestFinanceDbContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<TestFinanceDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new TestFinanceDbContext(options);
    }

    [Fact]
    public async Task Handle_EmptyIds_ReturnsEmptyList()
    {
        await using var db = CreateContext(nameof(Handle_EmptyIds_ReturnsEmptyList));
        var handler = new GetSettlementsByIdsQueryHandler(db);

        var result = await handler.Handle(new GetSettlementsByIdsQuery([]), CancellationToken.None);

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_MatchingIds_ReturnsOnlyRequested()
    {
        await using var db = CreateContext(nameof(Handle_MatchingIds_ReturnsOnlyRequested));
        var s1 = Settlement.Create("a@example.com", 100m, Guid.NewGuid(), "WZ/2026/0001");
        var s2 = Settlement.Create("b@example.com", 200m, Guid.NewGuid(), "WZ/2026/0002");
        var s3 = Settlement.Create("c@example.com", 300m, Guid.NewGuid(), "WZ/2026/0003");
        db.Settlements.AddRange(s1, s2, s3);
        await db.SaveChangesAsync();
        var handler = new GetSettlementsByIdsQueryHandler(db);

        var result = await handler.Handle(new GetSettlementsByIdsQuery([s1.Id, s3.Id]), CancellationToken.None);

        result.Should().HaveCount(2);
        result.Select(r => r.ContractorEmail).Should().BeEquivalentTo(["a@example.com", "c@example.com"]);
    }

    [Fact]
    public async Task Handle_NonExistentId_ReturnsEmptyList()
    {
        await using var db = CreateContext(nameof(Handle_NonExistentId_ReturnsEmptyList));
        var handler = new GetSettlementsByIdsQueryHandler(db);

        var result = await handler.Handle(new GetSettlementsByIdsQuery([Guid.NewGuid()]), CancellationToken.None);

        result.Should().BeEmpty();
    }
}
