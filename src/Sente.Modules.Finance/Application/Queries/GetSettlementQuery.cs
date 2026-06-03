using MediatR;
using Microsoft.EntityFrameworkCore;
using Sente.Modules.Finance.Application.DTOs;

namespace Sente.Modules.Finance.Application.Queries;

public record GetSettlementQuery(Guid Id) : IRequest<SettlementDto?>;

public class GetSettlementQueryHandler : IRequestHandler<GetSettlementQuery, SettlementDto?>
{
    private readonly IFinanceDbContext _db;

    public GetSettlementQueryHandler(IFinanceDbContext db) => _db = db;

    public async Task<SettlementDto?> Handle(GetSettlementQuery request, CancellationToken ct)
    {
        return await _db.Settlements
            .Where(s => s.Id == request.Id)
            .Select(s => new SettlementDto(s.Id, s.ContractorEmail, s.Amount,
                s.Status.ToString(), s.WzDocumentId, s.WzDocumentNumber, s.CreatedAt))
            .FirstOrDefaultAsync(ct);
    }
}
