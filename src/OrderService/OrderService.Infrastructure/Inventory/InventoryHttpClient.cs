/*
 
 Concrete implementation of IInventoryClient over HttpClient Explicit handling of downstream errors:
404 null
401/403  throws “Inventory authorization failed”
409 conflict on adjust  throws “Insufficient stock”

 */
using System.Net;
using System.Net.Http.Json;
using OrderService.Application.Abstractions;

namespace OrderService.Infrastructure.Inventory;

public  class InventoryHttpClient(HttpClient http) : IInventoryClient
{
    public async Task<InventoryProductDto?> GetProductAsync(Guid productId, CancellationToken ct)
    {
        var resp = await http.GetAsync($"/products/{productId}", ct);

        if (resp.StatusCode == HttpStatusCode.NotFound)
            return null;

        if (resp.StatusCode == HttpStatusCode.Unauthorized || resp.StatusCode == HttpStatusCode.Forbidden)
            throw new InvalidOperationException("Inventory authorization failed while reading product.");

        // For any other non-success, surface a controlled error (409 mapped by your middleware)
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException($"Inventory read failed: {(int)resp.StatusCode} {resp.ReasonPhrase}");

        return await resp.Content.ReadFromJsonAsync<InventoryProductDto>(cancellationToken: ct);
    }

    public async Task<InventoryProductDto?> AdjustQuantityAsync(Guid productId, int AdjustedStockQuantityChange, CancellationToken ct)
    {
        var resp = await http.PostAsJsonAsync($"/products/{productId}/adjust-quantity", new { AdjustedStockQuantityChange }, ct);

        if (resp.StatusCode == HttpStatusCode.NotFound)
            return null;

        if (resp.StatusCode == HttpStatusCode.Conflict)
            throw new InvalidOperationException("Insufficient stock.");



        if (resp.StatusCode == HttpStatusCode.Unauthorized || resp.StatusCode == HttpStatusCode.Forbidden)
            throw new InvalidOperationException("Inventory authorization failed while adjusting stock.");

        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException($"Inventory adjust failed: {(int)resp.StatusCode} {resp.ReasonPhrase}");

        return await resp.Content.ReadFromJsonAsync<InventoryProductDto>(cancellationToken: ct);
    }
}