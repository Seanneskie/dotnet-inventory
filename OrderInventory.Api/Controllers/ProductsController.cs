using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderInventory.Api.Data;
using OrderInventory.Api.Domain;

namespace OrderInventory.Api.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Product>>> List() =>
        await db.Products.AsNoTracking().OrderBy(p => p.Name).ToListAsync();

    [HttpPost]
    public async Task<ActionResult<Product>> Create(Product input, CancellationToken ct)
    {
        // FluentValidation handles validation
        db.Products.Add(input);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = input.Id }, input);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Product>> GetById(Guid id, CancellationToken ct)
    {
        var p = await db.Products.FindAsync([id], ct);
        return p is null ? NotFound() : Ok(p);
    }
}
