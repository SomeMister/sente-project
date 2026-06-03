using MediatR;
using Microsoft.EntityFrameworkCore;
using Sente.Modules.Finance.Application.DTOs;

namespace Sente.Modules.Finance.Application.Queries;

public record GetSettlementsQuery : IRequest<List<SettlementDto>>;

public class GetSettlementsQueryHandler : IRequestHandler<GetSettlementsQuery, List<SettlementDto>>
{
    private readonly IFinanceDbContext _db;

    public GetSettlementsQueryHandler(IFinanceDbContext db) => _db = db;

    public async Task<List<SettlementDto>> Handle(GetSettlementsQuery request, CancellationToken ct)
    {
        return await _db.Settlements
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => new SettlementDto(s.Id, s.ContractorEmail, s.Amount,
                s.Status.ToString(), s.WzDocumentId, s.WzDocumentNumber, s.CreatedAt))
            .ToListAsync(ct);
    }
}
