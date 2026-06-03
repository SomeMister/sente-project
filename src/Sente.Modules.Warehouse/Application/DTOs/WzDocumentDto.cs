namespace Sente.Modules.Warehouse.Application.DTOs;

public record WzDocumentDto(
    Guid Id,
    string Number,
    DateOnly IssueDate,
    string ContractorEmail,
    string Status,
    decimal TotalAmount,
    List<WzLineItemDto> ItemsList);
