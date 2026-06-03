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
