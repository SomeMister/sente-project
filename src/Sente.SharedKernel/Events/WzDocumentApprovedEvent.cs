using MediatR;

namespace Sente.SharedKernel.Events;

public record WzDocumentApprovedEvent(
    Guid WzDocumentId,
    string ContractorEmail,
    decimal TotalAmount,
    string WzDocumentNumber
) : INotification;
