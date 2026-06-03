using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Sente.Modules.Warehouse.Application;
using Sente.Modules.Warehouse.Application.Commands;
using Sente.Modules.Warehouse.Domain;
using Sente.SharedKernel.Events;

namespace Sente.Modules.Warehouse.Tests;

public class ApproveWzDocumentCommandHandlerTests
{
    private static TestWarehouseDbContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<TestWarehouseDbContext>()
            .UseInMemoryDatabase(dbName)
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new TestWarehouseDbContext(options);
    }

    private sealed class FakePublisher : IPublisher
    {
        public List<INotification> Published { get; } = [];
        public Func<INotification, CancellationToken, Task>? OnPublish { get; set; }

        public async Task Publish(object notification, CancellationToken cancellationToken = default)
        {
            if (notification is INotification n)
                await Publish(n, cancellationToken);
        }

        public async Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
            where TNotification : INotification
        {
            Published.Add(notification);
            if (OnPublish != null)
                await OnPublish(notification, cancellationToken);
        }
    }

    private static WzDocument DocumentWithItems(string email = "c@example.com", string number = "WZ/2026/0001")
    {
        var doc = WzDocument.Create(email, number);
        doc.AddItem("Widget", 100m, 2);
        return doc;
    }

    [Fact]
    public async Task Handle_DocumentNotFound_ThrowsNotFoundException()
    {
        await using var db = CreateContext(nameof(Handle_DocumentNotFound_ThrowsNotFoundException));
        var handler = new ApproveWzDocumentCommandHandler(db, new FakePublisher());

        var act = () => handler.Handle(new ApproveWzDocumentCommand(Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_DocumentWithNoItems_PublishesEventThenThrows()
    {
        await using var db = CreateContext(nameof(Handle_DocumentWithNoItems_PublishesEventThenThrows));
        var doc = WzDocument.Create("c@example.com", "WZ/2026/0001");
        db.WzDocuments.Add(doc);
        await db.SaveChangesAsync();
        var publisher = new FakePublisher();
        var handler = new ApproveWzDocumentCommandHandler(db, publisher);

        var act = () => handler.Handle(new ApproveWzDocumentCommand(doc.Id), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*items*");
        publisher.Published.Should().HaveCount(1);
        (await db.WzDocuments.FindAsync(doc.Id))!.Status.Should().Be(WzStatus.Draft);
    }

    [Fact]
    public async Task Handle_DocumentAlreadyApproved_PublishesEventThenThrows()
    {
        await using var db = CreateContext(nameof(Handle_DocumentAlreadyApproved_PublishesEventThenThrows));
        var doc = DocumentWithItems();
        doc.Approve();
        db.WzDocuments.Add(doc);
        await db.SaveChangesAsync();
        var publisher = new FakePublisher();
        var handler = new ApproveWzDocumentCommandHandler(db, publisher);

        var act = () => handler.Handle(new ApproveWzDocumentCommand(doc.Id), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*already approved*");
        publisher.Published.Should().HaveCount(1);
    }

    [Fact]
    public async Task Handle_PublisherThrows_DocumentRemainsInDraftAndExceptionPropagated()
    {
        await using var db = CreateContext(nameof(Handle_PublisherThrows_DocumentRemainsInDraftAndExceptionPropagated));
        var doc = DocumentWithItems();
        db.WzDocuments.Add(doc);
        await db.SaveChangesAsync();
        var publisher = new FakePublisher
        {
            OnPublish = (_, _) => throw new InvalidOperationException("Credit limit exceeded")
        };
        var handler = new ApproveWzDocumentCommandHandler(db, publisher);

        var act = () => handler.Handle(new ApproveWzDocumentCommand(doc.Id), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*Credit limit exceeded*");
        (await db.WzDocuments.FindAsync(doc.Id))!.Status.Should().Be(WzStatus.Draft);
    }

    [Fact]
    public async Task Handle_HappyPath_DocumentStatusBecomesApproved()
    {
        await using var db = CreateContext(nameof(Handle_HappyPath_DocumentStatusBecomesApproved));
        var doc = DocumentWithItems();
        db.WzDocuments.Add(doc);
        await db.SaveChangesAsync();
        var handler = new ApproveWzDocumentCommandHandler(db, new FakePublisher());

        await handler.Handle(new ApproveWzDocumentCommand(doc.Id), CancellationToken.None);

        (await db.WzDocuments.FindAsync(doc.Id))!.Status.Should().Be(WzStatus.Approved);
    }

    [Fact]
    public async Task Handle_HappyPath_PublishesCorrectEventData()
    {
        await using var db = CreateContext(nameof(Handle_HappyPath_PublishesCorrectEventData));
        var doc = WzDocument.Create("contractor@example.com", "WZ/2026/0042");
        doc.AddItem("Widget", 50m, 3);  // total = 150
        db.WzDocuments.Add(doc);
        await db.SaveChangesAsync();
        var publisher = new FakePublisher();
        var handler = new ApproveWzDocumentCommandHandler(db, publisher);

        await handler.Handle(new ApproveWzDocumentCommand(doc.Id), CancellationToken.None);

        var evt = publisher.Published.Should().ContainSingle()
            .Which.Should().BeOfType<WzDocumentApprovedEvent>().Subject;
        evt.WzDocumentId.Should().Be(doc.Id);
        evt.ContractorEmail.Should().Be("contractor@example.com");
        evt.TotalAmount.Should().Be(150m);
        evt.WzDocumentNumber.Should().Be("WZ/2026/0042");
    }
}
