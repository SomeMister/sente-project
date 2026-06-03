using System.Net.Http.Json;

namespace Sente.Blazor.Services;

public class ApiClient
{
    private readonly HttpClient _http;

    public ApiClient(HttpClient http) => _http = http;

    public Task<List<WzDocumentDto>?> GetDocumentsAsync() =>
        _http.GetFromJsonAsync<List<WzDocumentDto>>("api/wz-documents");

    public Task<WzDocumentDto?> GetDocumentAsync(Guid id) =>
        _http.GetFromJsonAsync<WzDocumentDto>($"api/wz-documents/{id}");

    public Task<List<string>?> GetContractorEmailsAsync() =>
        _http.GetFromJsonAsync<List<string>>("api/wz-documents/contractors");

    public async Task<(Guid Id, string? Error)> CreateDocumentAsync(string contractorEmail)
    {
        var response = await _http.PostAsJsonAsync("api/wz-documents", new { contractorEmail });
        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadFromJsonAsync<ErrorResponse>();
            return (Guid.Empty, err?.Error ?? "Failed to create document.");
        }
        var result = await response.Content.ReadFromJsonAsync<CreateDocumentResponse>();
        return (result!.Id, null);
    }

    public async Task<(bool Success, string? Error)> AddItemAsync(Guid documentId, string productName, decimal unitPrice, int quantity)
    {
        var response = await _http.PostAsJsonAsync(
            $"api/wz-documents/{documentId}/items",
            new { productName, unitPrice, quantity });
        if (response.IsSuccessStatusCode) return (true, null);
        var err = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        return (false, err?.Error ?? "Failed to add item.");
    }

    public async Task<(bool Success, string? Error)> RemoveItemAsync(Guid documentId, Guid itemId)
    {
        var response = await _http.DeleteAsync($"api/wz-documents/{documentId}/items/{itemId}");
        if (response.IsSuccessStatusCode) return (true, null);
        var err = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        return (false, err?.Error ?? "Failed to remove item.");
    }

    public async Task<(bool Success, string? Error)> ApproveDocumentAsync(Guid documentId)
    {
        var response = await _http.PostAsync($"api/wz-documents/{documentId}/approve", null);
        if (response.IsSuccessStatusCode) return (true, null);
        var err = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        return (false, err?.Error);
    }

    public async Task<byte[]> ExportDocumentsAsync(IEnumerable<Guid> ids)
    {
        var idList = ids.ToList();
        if (idList.Count == 0)
            return [];
        var idParam = string.Join(",", idList);
        return await _http.GetByteArrayAsync($"api/wz-documents/export?ids={idParam}");
    }

    public async Task<byte[]> ExportSettlementsAsync(IEnumerable<Guid> ids)
    {
        var idList = ids.ToList();
        if (idList.Count == 0)
            return [];
        var idParam = string.Join(",", idList);
        return await _http.GetByteArrayAsync($"api/finance/settlements/export?ids={idParam}");
    }

    public Task<List<SettlementDto>?> GetSettlementsAsync() =>
        _http.GetFromJsonAsync<List<SettlementDto>>("api/finance/settlements");

    public Task<SettlementDto?> GetSettlementAsync(Guid id) =>
        _http.GetFromJsonAsync<SettlementDto>($"api/finance/settlements/{id}");

    public async Task<(bool Success, string? Error)> PaySettlementAsync(Guid id)
    {
        var response = await _http.PostAsync($"api/finance/settlements/{id}/pay", null);
        if (response.IsSuccessStatusCode) return (true, null);
        var err = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        return (false, err?.Error);
    }

    public Task<AppSettingsDto?> GetSettingsAsync() =>
        _http.GetFromJsonAsync<AppSettingsDto>("api/finance/settings");

    public async Task UpdateCreditLimitAsync(decimal creditLimit)
    {
        var response = await _http.PutAsJsonAsync("api/finance/settings", new { creditLimit });
        response.EnsureSuccessStatusCode();
    }
}

public record WzLineItemDto(Guid Id, string ProductName, decimal UnitPrice, int Quantity);
public record WzDocumentDto(Guid Id, string Number, DateOnly IssueDate, string ContractorEmail,
    string Status, decimal TotalAmount, List<WzLineItemDto> ItemsList);
public record SettlementDto(Guid Id, string ContractorEmail, decimal Amount, string Status,
    Guid WzDocumentId, string WzDocumentNumber, DateTime CreatedAt);
public record AppSettingsDto(decimal CreditLimit);
public record CreateDocumentResponse(Guid Id);
public record ErrorResponse(string Error);
