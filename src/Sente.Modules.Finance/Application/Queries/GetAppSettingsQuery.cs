using MediatR;
using Microsoft.EntityFrameworkCore;
using Sente.Modules.Finance.Application.DTOs;

namespace Sente.Modules.Finance.Application.Queries;

public record GetAppSettingsQuery : IRequest<AppSettingsDto>;

public class GetAppSettingsQueryHandler : IRequestHandler<GetAppSettingsQuery, AppSettingsDto>
{
    private readonly IFinanceDbContext _db;

    public GetAppSettingsQueryHandler(IFinanceDbContext db) => _db = db;

    public async Task<AppSettingsDto> Handle(GetAppSettingsQuery request, CancellationToken ct)
    {
        var s = await _db.AppSettings.FirstAsync(ct);
        return new AppSettingsDto(s.Id, s.CreditLimit);
    }
}
