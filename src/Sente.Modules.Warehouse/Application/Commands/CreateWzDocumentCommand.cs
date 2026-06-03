using MediatR;
using Microsoft.EntityFrameworkCore;
using Sente.Modules.Warehouse.Domain;

namespace Sente.Modules.Warehouse.Application.Commands;

public record CreateWzDocumentCommand(string ContractorEmail) : IRequest<Guid>;

public class CreateWzDocumentCommandHandler : IRequestHandler<CreateWzDocumentCommand, Guid>
{
    private readonly IWarehouseDbContext _db;

    public CreateWzDocumentCommandHandler(IWarehouseDbContext db) => _db = db;

    public async Task<Guid> Handle(CreateWzDocumentCommand request, CancellationToken ct)
    {
        while (true)
        {
            var number = await GenerateNextNumberAsync(ct);
            var doc = WzDocument.Create(request.ContractorEmail, number);
            _db.WzDocuments.Add(doc);
            try
            {
                await _db.SaveChangesAsync(ct);
                return doc.Id;
            }
            catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("UNIQUE") == true)
            {
                _db.WzDocuments.Remove(doc);
            }
        }
    }

    private async Task<string> GenerateNextNumberAsync(CancellationToken ct)
    {
        var year = DateTime.UtcNow.Year;
        var prefix = $"WZ/{year}/";
        var numbers = await _db.WzDocuments
            .Where(d => d.Number.StartsWith(prefix))
            .Select(d => d.Number)
            .ToListAsync(ct);
        var maxSeq = numbers
            .Select(n => int.TryParse(n[prefix.Length..], out var seq) ? seq : 0)
            .DefaultIfEmpty(0)
            .Max();
        return $"{prefix}{maxSeq + 1:D4}";
    }
}
