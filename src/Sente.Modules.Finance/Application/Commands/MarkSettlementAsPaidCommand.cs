using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Sente.Modules.Finance.Application.Commands;

public record MarkSettlementAsPaidCommand(Guid SettlementId) : IRequest;

public class MarkSettlementAsPaidCommandHandler : IRequestHandler<MarkSettlementAsPaidCommand>
{
    private readonly IFinanceDbContext _db;

    public MarkSettlementAsPaidCommandHandler(IFinanceDbContext db) => _db = db;

    public async Task Handle(MarkSettlementAsPaidCommand request, CancellationToken ct)
    {
        var settlement = await _db.Settlements.FirstOrDefaultAsync(s => s.Id == request.SettlementId, ct)
            ?? throw new NotFoundException("Settlement not found.");

        settlement.MarkAsPaid();
        await _db.SaveChangesAsync(ct);
    }
}
