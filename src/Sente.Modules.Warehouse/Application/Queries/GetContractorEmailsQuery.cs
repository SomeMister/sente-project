using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Sente.Modules.Warehouse.Application.Queries;

public record GetContractorEmailsQuery : IRequest<List<string>>;

public class GetContractorEmailsQueryHandler : IRequestHandler<GetContractorEmailsQuery, List<string>>
{
    private readonly IWarehouseDbContext _db;

    public GetContractorEmailsQueryHandler(IWarehouseDbContext db) => _db = db;

    public async Task<List<string>> Handle(GetContractorEmailsQuery request, CancellationToken ct) =>
        await _db.WzDocuments
            .Select(d => d.ContractorEmail)
            .Distinct()
            .OrderBy(e => e)
            .ToListAsync(ct);
}
