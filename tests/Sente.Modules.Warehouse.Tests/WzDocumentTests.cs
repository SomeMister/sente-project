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
