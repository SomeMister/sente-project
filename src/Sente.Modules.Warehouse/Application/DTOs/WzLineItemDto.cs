namespace Sente.Modules.Warehouse.Application.DTOs;

public record WzLineItemDto(Guid Id, string ProductName, decimal UnitPrice, int Quantity);
