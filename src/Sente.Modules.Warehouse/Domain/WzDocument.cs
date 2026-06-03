namespace Sente.Modules.Warehouse.Domain;

public class WzDocument
{
    public Guid Id { get; private set; }
    public string Number { get; private set; } = string.Empty;
    public DateOnly IssueDate { get; private set; }
    public string ContractorEmail { get; private set; } = string.Empty;
    public WzStatus Status { get; private set; }

    private readonly List<WzLineItem> _itemsList = new();
    public IReadOnlyList<WzLineItem> ItemsList => _itemsList.AsReadOnly();

    public decimal TotalAmount => _itemsList.Sum(i => i.UnitPrice * i.Quantity);

    private WzDocument() { }

    public static WzDocument Create(string contractorEmail, string number)
    {
        return new WzDocument
        {
            Id = Guid.NewGuid(),
            Number = number,
            IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
            ContractorEmail = contractorEmail,
            Status = WzStatus.Draft
        };
    }

    public void AddItem(string productName, decimal unitPrice, int quantity)
    {
        if (Status == WzStatus.Approved)
            throw new InvalidOperationException("Cannot modify an approved document.");
        if (unitPrice <= 0)
            throw new ArgumentException("Unit price must be greater than zero.", nameof(unitPrice));
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));
        _itemsList.Add(WzLineItem.Create(Id, productName, unitPrice, quantity));
    }

    public void RemoveItem(Guid itemId)
    {
        if (Status == WzStatus.Approved)
            throw new InvalidOperationException("Cannot modify an approved document.");
        var item = _itemsList.FirstOrDefault(i => i.Id == itemId)
            ?? throw new InvalidOperationException("Item not found.");
        _itemsList.Remove(item);
    }

    public void Approve()
    {
        if (Status == WzStatus.Approved)
            throw new InvalidOperationException("Document is already approved.");
        if (_itemsList.Count == 0)
            throw new InvalidOperationException("Cannot approve a document without items.");
        Status = WzStatus.Approved;
    }
}
