using MediatR;
using Microsoft.EntityFrameworkCore;
using Sente.Modules.Finance.Application.DTOs;

namespace Sente.Modules.Finance.Application.Queries;

public record GetSettlementsByIdsQuery(IReadOnlyList<Guid> Ids) : IRequest<List<SettlementDto>>;

public class GetSettlementsByIdsQueryHandler : IRequestHandler<GetSettlementsByIdsQuery, List<SettlementDto>>
{
    private readonly IFinanceDbContext _db;

    public GetSettlementsByIdsQueryHandler(IFinanceDbContext db) => _db = db;

    public async Task<List<SettlementDto>> Handle(GetSettlementsByIdsQuery request, CancellationToken ct)
    {
        return await _db.Settlements
            .Where(s => request.Ids.Contains(s.Id))
            .Select(s => new SettlementDto(s.Id, s.ContractorEmail, s.Amount,
                s.Status.ToString(), s.WzDocumentId, s.WzDocumentNumber, s.CreatedAt))
            .ToListAsync(ct);
    }
}
