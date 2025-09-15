namespace OrderInventory.Api.Domain;

public enum InventoryTransactionType { AdjustmentIncrease=1, AdjustmentDecrease=2, Consumption=3, Receive=4, TransferOut=5, TransferIn=6 }

public class InventoryTransaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = default!;

    public InventoryTransactionType Type { get; set; }
    public int Quantity { get; set; }              // positive numbers
    public string? Reference { get; set; }         // e.g., OrderId
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
