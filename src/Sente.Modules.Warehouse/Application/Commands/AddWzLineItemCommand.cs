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
            ?? throw new NotFoundException("Document not found.");

        doc.AddItem(request.ProductName, request.UnitPrice, request.Quantity);
        await _db.SaveChangesAsync(ct);
    }
}
