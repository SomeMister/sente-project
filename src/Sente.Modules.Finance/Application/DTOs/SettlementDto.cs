namespace Sente.Modules.Finance.Application.DTOs;

public record SettlementDto(
    Guid Id,
    string ContractorEmail,
    decimal Amount,
    string Status,
    Guid WzDocumentId,
    string WzDocumentNumber,
    DateTime CreatedAt);
