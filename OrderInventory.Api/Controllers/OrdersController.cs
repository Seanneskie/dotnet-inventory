using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderInventory.Api.Data;
using OrderInventory.Api.Domain;

namespace OrderInventory.Api.Controllers;

public record PlaceOrderItem(Guid ProductId, int Quantity);
public record PlaceOrderRequest(List<PlaceOrderItem> Items);

[ApiController]
[Route("api/orders")]
public class OrdersController(AppDbContext db) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<Order>> Place([FromBody] PlaceOrderRequest req, CancellationToken ct)
    {
        // Idempotency (optional quick check): require Idempotency-Key header for writes
        if (!Request.Headers.TryGetValue("Idempotency-Key", out var key) || string.IsNullOrWhiteSpace(key))
            return Problem(title: "Missing Idempotency-Key header", statusCode: 400);

        var route = HttpContext.Request.Path.Value ?? "/api/orders";
        var existing = await db.IdempotencyRecords.SingleOrDefaultAsync(x => x.Key == key && x.Route == route, ct);
        if (existing is not null) return Conflict(new { message = "Duplicate submission (idempotent)", key });

        using var tx = await db.Database.BeginTransactionAsync(ct);

        var productIds = req.Items.Select(i => i.ProductId).ToList();
        var products = await db.Products.Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

        // Validate stock
        foreach (var i in req.Items)
        {
            if (!products.TryGetValue(i.ProductId, out var p))
                return Problem(title: $"Product {i.ProductId} not found", statusCode: 404);
            if (i.Quantity <= 0)
                return Problem(title: "Quantity must be > 0", statusCode: 400);
            if (p.QuantityOnHand < i.Quantity)
                return Problem(title: $"Insufficient stock for SKU {p.Sku}", statusCode: 409);
        }

        // Reserve & decrement
        foreach (var i in req.Items)
        {
            var p = products[i.ProductId];
            p.QuantityOnHand -= i.Quantity; // will use xmin optimistic concurrency
        }

        var order = new Order
        {
            Items = req.Items.Select(i =>
            {
                var p = products[i.ProductId];
                return new OrderItem
                {
                    ProductId = p.Id,
                    Quantity = i.Quantity,
                    UnitPrice = p.Price
                };
            }).ToList()
        };
        order.Total = order.Items.Sum(x => x.UnitPrice * x.Quantity);

        db.Orders.Add(order);

        // Inventory transaction log
        foreach (var i in req.Items)
        {
            db.InventoryTransactions.Add(new InventoryTransaction
            {
                ProductId = i.ProductId,
                Type = InventoryTransactionType.Consumption,
                Quantity = i.Quantity,
                Reference = order.Id.ToString()
            });
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Problem(title: "Concurrent update detected, retry the request", statusCode: 409);
        }

        // Mark idempotency record
        db.IdempotencyRecords.Add(new IdempotencyRecord
        {
            Key = key!,
            Route = route,
            StatusCode = 201,
            ResponseHash = $"{order.Id}" // (keep simple; for prod compute SHA-256 of body)
        });

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Order>> GetById(Guid id, CancellationToken ct)
    {
        var o = await db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id, ct);
        return o is null ? NotFound() : Ok(o);
    }
}
