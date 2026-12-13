# Custom ADO.NET Data Service

ASP.NET Core 8 Web API sample demonstrating connected and disconnected ADO.NET, parameterized CRUD, SQL transactions, JSON endpoints, and in-memory caching.

## Requirements
- .NET 8 SDK
- SQL Server or SQL Server LocalDB

## Setup
1. Update `ConnectionStrings:DefaultConnection` in `appsettings.json` for your SQL Server.
2. Execute `Database/schema.sql` in SQL Server Management Studio.
3. Run from this folder:
   ```bash
   dotnet restore
   dotnet run
   ```
4. Test using Postman or curl at the local URL printed by the app.

## Endpoints

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/products` | List products (memory cached) |
| GET | `/api/products/{id}` | Get one product |
| POST | `/api/products` | Create |
| PUT | `/api/products/{id}` | Update |
| DELETE | `/api/products/{id}` | Delete |
| GET | `/api/products/catalog/dataset` | Disconnected DataSet read |
| POST | `/api/orders` | Transactional multi-table order |

### Create product JSON
```json
{ "name": "USB-C Hub", "price": 2499.00, "stock": 12 }
```

### Create order JSON
```json
{
  "customerId": 101,
  "items": [
    { "productId": 1, "quantity": 2 },
    { "productId": 2, "quantity": 1 }
  ]
}
```

## Design notes
- CRUD operations use `SqlConnection` and `SqlCommand` with typed parameters.
- The DataSet endpoint uses `SqlDataAdapter.Fill`; the database connection is closed when the method returns.
- Order header, order lines, and stock decrements share one transaction. Any failure rolls back all changes.
- `IMemoryCache` caches the product list. Change `Cache:ExpirationSeconds` to configure expiry. Create, update, delete, and order creation invalidate the cached list.
- For production, store credentials in environment variables/user secrets and add authentication, authorization, logging, and migrations.

## Structure
`Controllers/` API endpoints · `Data/` repository and cache configuration · `Models/` DTOs · `Database/` SQL setup.
