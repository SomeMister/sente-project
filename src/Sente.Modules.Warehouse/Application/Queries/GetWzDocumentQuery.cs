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
