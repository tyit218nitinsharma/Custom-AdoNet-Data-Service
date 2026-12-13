using CustomAdoNetDataService.Data;
using CustomAdoNetDataService.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
namespace CustomAdoNetDataService.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ProductsController(IProductRepository repo, IMemoryCache cache, ICacheSettings settings) : ControllerBase
{
    private const string CacheKey = "products:all";

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<Product>>> GetAll(CancellationToken ct)
    {
        if (!cache.TryGetValue(CacheKey, out IReadOnlyList<Product>? products))
        {
            products = await repo.GetAllAsync(ct);
            cache.Set(CacheKey, products, settings.Expiration);
        }
        return Ok(products);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Product>> GetById(int id, CancellationToken ct)
    {
        var product = await repo.GetByIdAsync(id, ct);
        return product is null ? NotFound() : Ok(product);
    }

    [HttpPost]
    public async Task<ActionResult<Product>> Create(Product product, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(product.Name) || product.Price < 0 || product.Stock < 0)
            return BadRequest("Name is required; price and stock must be non-negative.");
        product.Id = await repo.CreateAsync(product, ct);
        cache.Remove(CacheKey);
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Product product, CancellationToken ct)
    {
        if (id != product.Id) return BadRequest("Route id must match product id.");
        if (string.IsNullOrWhiteSpace(product.Name) || product.Price < 0 || product.Stock < 0)
            return BadRequest("Invalid product values.");
        if (!await repo.UpdateAsync(product, ct)) return NotFound();
        cache.Remove(CacheKey);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        if (!await repo.DeleteAsync(id, ct)) return NotFound();
        cache.Remove(CacheKey);
        return NoContent();
    }

    [HttpGet("catalog/dataset")]
    public async Task<IActionResult> GetDataSet(CancellationToken ct)
    {
        var ds = await repo.GetProductsDataSetAsync(ct);
        return Ok(ds.Tables["Products"]);
    }

    [HttpPost("~/api/orders")]
    public async Task<IActionResult> CreateOrder(CreateOrderRequest request, CancellationToken ct)
    {
        try
        {
            int id = await repo.CreateOrderAsync(request, ct);
            cache.Remove(CacheKey);
            return Created($"/api/orders/{id}", new { orderId = id });
        }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
        catch (InvalidOperationException ex) { return Conflict(ex.Message); }
    }
}