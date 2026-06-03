using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Sente.Modules.Finance.Application.Commands;

public record UpdateCreditLimitCommand(decimal CreditLimit) : IRequest;

public class UpdateCreditLimitCommandHandler : IRequestHandler<UpdateCreditLimitCommand>
{
    private readonly IFinanceDbContext _db;

    public UpdateCreditLimitCommandHandler(IFinanceDbContext db) => _db = db;

    public async Task Handle(UpdateCreditLimitCommand request, CancellationToken ct)
    {
        var settings = await _db.AppSettings.FirstAsync(ct);
        settings.UpdateCreditLimit(request.CreditLimit);
        await _db.SaveChangesAsync(ct);
    }
}
