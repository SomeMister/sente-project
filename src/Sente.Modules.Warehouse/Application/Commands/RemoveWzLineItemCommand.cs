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
            ?? throw new NotFoundException("Document not found.");

        doc.RemoveItem(request.ItemId);
        await _db.SaveChangesAsync(ct);
    }
}
