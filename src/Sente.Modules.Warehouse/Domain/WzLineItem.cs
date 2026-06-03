namespace Sente.Modules.Warehouse.Domain;

public class WzLineItem
{
    public Guid Id { get; private set; }
    public Guid WzDocumentId { get; private set; }
    public string ProductName { get; private set; } = string.Empty;
    public decimal UnitPrice { get; private set; }
    public int Quantity { get; private set; }

    private WzLineItem() { }

    internal static WzLineItem Create(Guid wzDocumentId, string productName, decimal unitPrice, int quantity)
    {
        return new WzLineItem
        {
            Id = Guid.NewGuid(),
            WzDocumentId = wzDocumentId,
            ProductName = productName,
            UnitPrice = unitPrice,
            Quantity = quantity
        };
    }
}
