using CustomAdoNetDataService.Models;
using Microsoft.Data.SqlClient;
using System.Data;
namespace CustomAdoNetDataService.Data;

public sealed class ProductRepository(IConfiguration configuration) : IProductRepository
{
    private readonly string _cs = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("DefaultConnection is not configured.");

    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken ct)
    {
        const string sql = "SELECT Id, Name, Price, Stock FROM dbo.Products ORDER BY Id;";
        var list = new List<Product>();
        await using var con = new SqlConnection(_cs);
        await using var cmd = new SqlCommand(sql, con);
        await con.OpenAsync(ct);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) list.Add(Map(reader));
        return list;
    }

    public async Task<Product?> GetByIdAsync(int id, CancellationToken ct)
    {
        await using var con = new SqlConnection(_cs);
        await using var cmd = new SqlCommand("SELECT Id, Name, Price, Stock FROM dbo.Products WHERE Id=@Id;", con);
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        await con.OpenAsync(ct);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? Map(reader) : null;
    }

    public async Task<int> CreateAsync(Product p, CancellationToken ct)
    {
        const string sql = "INSERT INTO dbo.Products(Name,Price,Stock) OUTPUT INSERTED.Id VALUES(@Name,@Price,@Stock);";
        await using var con = new SqlConnection(_cs);
        await using var cmd = new SqlCommand(sql, con);
        AddParameters(cmd, p);
        await con.OpenAsync(ct);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task<bool> UpdateAsync(Product p, CancellationToken ct)
    {
        const string sql = "UPDATE dbo.Products SET Name=@Name,Price=@Price,Stock=@Stock WHERE Id=@Id;";
        await using var con = new SqlConnection(_cs);
        await using var cmd = new SqlCommand(sql, con);
        AddParameters(cmd, p);
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = p.Id;
        await con.OpenAsync(ct);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        await using var con = new SqlConnection(_cs);
        await using var cmd = new SqlCommand("DELETE FROM dbo.Products WHERE Id=@Id;", con);
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        await con.OpenAsync(ct);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    // Disconnected ADO.NET model: SqlDataAdapter fills a DataSet.
    public async Task<DataSet> GetProductsDataSetAsync(CancellationToken ct)
    {
        var ds = new DataSet("ProductCatalog");
        await using var con = new SqlConnection(_cs);
        await using var cmd = new SqlCommand("SELECT Id,Name,Price,Stock FROM dbo.Products ORDER BY Name;", con);
        await con.OpenAsync(ct);
        using var adapter = new SqlDataAdapter(cmd);
        ct.ThrowIfCancellationRequested();
        adapter.Fill(ds, "Products");
        return ds;
    }

    // Order header, order lines, and stock changes commit or roll back together.
    public async Task<int> CreateOrderAsync(CreateOrderRequest request, CancellationToken ct)
    {
        if (request.Items.Count == 0 || request.Items.Any(x => x.Quantity <= 0))
            throw new ArgumentException("Order items must have positive quantities.");

        await using var con = new SqlConnection(_cs);
        await con.OpenAsync(ct);
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync(ct);
        try
        {
            await using var order = new SqlCommand(
                "INSERT INTO dbo.Orders(CustomerId,CreatedAt) OUTPUT INSERTED.Id VALUES(@CustomerId,SYSUTCDATETIME());", con, tx);
            order.Parameters.Add("@CustomerId", SqlDbType.Int).Value = request.CustomerId;
            int orderId = Convert.ToInt32(await order.ExecuteScalarAsync(ct));

            foreach (var item in request.Items)
            {
                await using var stock = new SqlCommand(
                    "UPDATE dbo.Products SET Stock=Stock-@Qty WHERE Id=@ProductId AND Stock>=@Qty;", con, tx);
                stock.Parameters.Add("@Qty", SqlDbType.Int).Value = item.Quantity;
                stock.Parameters.Add("@ProductId", SqlDbType.Int).Value = item.ProductId;
                if (await stock.ExecuteNonQueryAsync(ct) == 0)
                    throw new InvalidOperationException($"Product {item.ProductId} is unavailable or has insufficient stock.");

                await using var line = new SqlCommand(
                    "INSERT INTO dbo.OrderItems(OrderId,ProductId,Quantity) VALUES(@OrderId,@ProductId,@Qty);", con, tx);
                line.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
                line.Parameters.Add("@ProductId", SqlDbType.Int).Value = item.ProductId;
                line.Parameters.Add("@Qty", SqlDbType.Int).Value = item.Quantity;
                await line.ExecuteNonQueryAsync(ct);
            }
            await tx.CommitAsync(ct);
            return orderId;
        }
        catch
        {
            await tx.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private static Product Map(SqlDataReader r) => new()
    {
        Id = r.GetInt32(0), Name = r.GetString(1), Price = r.GetDecimal(2), Stock = r.GetInt32(3)
    };
    private static void AddParameters(SqlCommand cmd, Product p)
    {
        cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 120).Value = p.Name;
        var price = cmd.Parameters.Add("@Price", SqlDbType.Decimal);
        price.Precision = 10; price.Scale = 2; price.Value = p.Price;
        cmd.Parameters.Add("@Stock", SqlDbType.Int).Value = p.Stock;
    }
}