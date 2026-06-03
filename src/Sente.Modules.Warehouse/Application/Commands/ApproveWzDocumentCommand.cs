using MediatR;
using Microsoft.EntityFrameworkCore;
using Sente.SharedKernel.Events;
using System.Data;

namespace Sente.Modules.Warehouse.Application.Commands;

public record ApproveWzDocumentCommand(Guid DocumentId) : IRequest;

public class ApproveWzDocumentCommandHandler : IRequestHandler<ApproveWzDocumentCommand>
{
    private readonly IWarehouseDbContext _db;
    private readonly IPublisher _publisher;

    public ApproveWzDocumentCommandHandler(IWarehouseDbContext db, IPublisher publisher)
    {
        _db = db;
        _publisher = publisher;
    }

    public async Task Handle(ApproveWzDocumentCommand request, CancellationToken ct)
    {
        // BEGIN IMMEDIATE in SQLite — acquires a reserved lock upfront so no concurrent
        // writer can start between our credit-limit read and the subsequent SaveChangesAsync.
        using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var doc = await _db.WzDocuments
            .Include(d => d.ItemsList)
            .FirstOrDefaultAsync(d => d.Id == request.DocumentId, ct)
            ?? throw new NotFoundException("Document not found.");

        // Publish before Approve so Finance handler participates in the same unit of work.
        // If credit limit is exceeded the handler throws, SaveChangesAsync is never called.
        await _publisher.Publish(new WzDocumentApprovedEvent(
            doc.Id, doc.ContractorEmail, doc.TotalAmount, doc.Number), ct);

        doc.Approve();
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}
