namespace OrderInventory.Api.Domain;

public class IdempotencyRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Key { get; set; } = default!;     // Idempotency-Key header
    public string Route { get; set; } = default!;
    public int StatusCode { get; set; }
    public string ResponseHash { get; set; } = default!; // hash of response body
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
