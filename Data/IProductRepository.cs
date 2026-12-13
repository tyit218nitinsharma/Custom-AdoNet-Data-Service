using CustomAdoNetDataService.Models;
using System.Data;
namespace CustomAdoNetDataService.Data;
public interface IProductRepository
{
    Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken ct);
    Task<Product?> GetByIdAsync(int id, CancellationToken ct);
    Task<int> CreateAsync(Product product, CancellationToken ct);
    Task<bool> UpdateAsync(Product product, CancellationToken ct);
    Task<bool> DeleteAsync(int id, CancellationToken ct);
    Task<DataSet> GetProductsDataSetAsync(CancellationToken ct);
    Task<int> CreateOrderAsync(CreateOrderRequest request, CancellationToken ct);
}