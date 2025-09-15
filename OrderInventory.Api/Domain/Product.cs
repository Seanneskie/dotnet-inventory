using System;
using System.ComponentModel.DataAnnotations;

namespace OrderInventory.Api.Domain;

public class Product
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(32)]
    public string Sku { get; set; } = default!;

    [Required, MaxLength(128)]
    public string Name { get; set; } = default!;

    public decimal Price { get; set; }
    public int QuantityOnHand { get; set; }

    // Mapped to PostgreSQL system column "xmin" for optimistic concurrency
    public uint Version { get; private set; }
}
