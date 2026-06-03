namespace Sente.Modules.Finance.Domain;

public class Settlement
{
    public Guid Id { get; private set; }
    public string ContractorEmail { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public SettlementStatus Status { get; private set; }
    public Guid WzDocumentId { get; private set; }
    public string WzDocumentNumber { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    private Settlement() { }

    public static Settlement Create(string contractorEmail, decimal amount, Guid wzDocumentId, string wzDocumentNumber)
    {
        return new Settlement
        {
            Id = Guid.NewGuid(),
            ContractorEmail = contractorEmail,
            Amount = amount,
            Status = SettlementStatus.Unpaid,
            WzDocumentId = wzDocumentId,
            WzDocumentNumber = wzDocumentNumber,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void MarkAsPaid()
    {
        if (Status == SettlementStatus.Paid)
            throw new InvalidOperationException("Settlement is already paid.");
        Status = SettlementStatus.Paid;
    }
}
