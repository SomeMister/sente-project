using MediatR;
using Microsoft.EntityFrameworkCore;
using Sente.Modules.Finance.Domain;
using Sente.SharedKernel.Events;

namespace Sente.Modules.Finance.Application.EventHandlers;

public class WzDocumentApprovedEventHandler : INotificationHandler<WzDocumentApprovedEvent>
{
    private readonly IFinanceDbContext _db;

    public WzDocumentApprovedEventHandler(IFinanceDbContext db) => _db = db;

    public async Task Handle(WzDocumentApprovedEvent notification, CancellationToken ct)
    {
        var settings = await _db.AppSettings.FirstOrDefaultAsync(ct)
            ?? throw new InvalidOperationException("Application settings not found. Ensure the database is seeded.");

        var unpaidTotal = await _db.Settlements
            .Where(s => s.ContractorEmail == notification.ContractorEmail
                     && s.Status == SettlementStatus.Unpaid)
            .SumAsync(s => s.Amount, ct);

        if (unpaidTotal + notification.TotalAmount > settings.CreditLimit)
            throw new InvalidOperationException(
                $"Credit limit exceeded. Limit: {settings.CreditLimit:F2}, " +
                $"Current unpaid: {unpaidTotal:F2}, New amount: {notification.TotalAmount:F2}");

        // Intentionally does not call SaveChangesAsync — participates in ApproveWzDocumentCommand's unit of work.
        _db.Settlements.Add(Settlement.Create(
            notification.ContractorEmail, notification.TotalAmount,
            notification.WzDocumentId, notification.WzDocumentNumber));
    }
}
