CREATE DATABASE CustomAdoNetDemo;
GO
USE CustomAdoNetDemo;
GO
CREATE TABLE dbo.Products (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(120) NOT NULL,
    Price DECIMAL(10,2) NOT NULL CHECK (Price >= 0),
    Stock INT NOT NULL CHECK (Stock >= 0)
);
CREATE TABLE dbo.Orders (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    CustomerId INT NOT NULL,
    CreatedAt DATETIME2 NOT NULL
);
CREATE TABLE dbo.OrderItems (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    OrderId INT NOT NULL REFERENCES dbo.Orders(Id),
    ProductId INT NOT NULL REFERENCES dbo.Products(Id),
    Quantity INT NOT NULL CHECK (Quantity > 0)
);
INSERT INTO dbo.Products(Name,Price,Stock) VALUES
(N'Keyboard',1299.00,25),(N'Mouse',599.00,40),(N'Monitor',8999.00,10);
GO