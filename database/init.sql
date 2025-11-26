/************************************************************/
/* 1. CREACIÓN DE LA BASE DE DATOS          */
/************************************************************/

-- Verifica si la DB existe. Si existe, se elimina.
IF DB_ID(N'PruebaTecnicaDB') IS NOT NULL
BEGIN
    ALTER DATABASE [PruebaTecnicaDB] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [PruebaTecnicaDB];
END
GO

CREATE DATABASE [PruebaTecnicaDB];
GO

USE [PruebaTecnicaDB];
GO

/************************************************************/
/* 2. CREACIÓN DE TIPO DE TABLA (PARA SP)         */
/************************************************************/

-- Tipo de tabla para pasar los detalles de la venta al SP [sp_RegisterSale]
IF TYPE_ID(N'SaleDetailType') IS NOT NULL
    DROP TYPE dbo.SaleDetailType;
GO

CREATE TYPE dbo.SaleDetailType AS TABLE (
    ProductoId INT NOT NULL,
    Cantidad INT NOT NULL,
    PrecioUnitario DECIMAL(18, 2) NOT NULL
);
GO

/************************************************************/
/* 3. CREACIÓN DE TABLAS                  */
/************************************************************/

CREATE TABLE dbo.Productos (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Nombre NVARCHAR(200) NOT NULL,
    Precio DECIMAL(18,2) NOT NULL,
    Stock INT NOT NULL
);

CREATE TABLE dbo.Clientes (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Nombre NVARCHAR(200) NOT NULL,
    Email NVARCHAR(320) UNIQUE NOT NULL
);

CREATE TABLE dbo.Ventas (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Fecha DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    ClienteId INT NOT NULL,
    CONSTRAINT FK_Ventas_Clientes FOREIGN KEY (ClienteId) REFERENCES dbo.Clientes(Id)
);

CREATE TABLE dbo.DetalleVenta (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    VentaId INT NOT NULL,
    ProductoId INT NOT NULL,
    Cantidad INT NOT NULL CHECK (Cantidad > 0),
    PrecioUnitario DECIMAL(18,2) NOT NULL,
    CONSTRAINT FK_DetalleVenta_Ventas FOREIGN KEY (VentaId) REFERENCES dbo.Ventas(Id),
    CONSTRAINT FK_DetalleVenta_Productos FOREIGN KEY (ProductoId) REFERENCES dbo.Productos(Id)
);
GO

/************************************************************/
/* 4. CREACIÓN DE ÍNDICES                   */
/************************************************************/

CREATE INDEX IX_DetalleVenta_ProductoId ON dbo.DetalleVenta(ProductoId);
CREATE INDEX IX_DetalleVenta_VentaId ON dbo.DetalleVenta(VentaId);
CREATE INDEX IX_Ventas_ClienteId ON dbo.Ventas(ClienteId);
GO

/************************************************************/
/* 5. CREACIÓN DE VISTAS                    */
/************************************************************/

-- Vista: Productos más vendidos
IF OBJECT_ID('vw_ProductosMasVendidos', 'V') IS NOT NULL
    DROP VIEW vw_ProductosMasVendidos;
GO
CREATE VIEW vw_ProductosMasVendidos AS
SELECT 
    p.Id AS ProductoId, 
    p.Nombre, 
    ISNULL(SUM(d.Cantidad), 0) AS CantidadVendida
FROM dbo.Productos AS p 
LEFT OUTER JOIN dbo.DetalleVenta AS d ON d.ProductoId = p.Id
GROUP BY p.Id, p.Nombre;
GO

-- Vista: Stock actual
IF OBJECT_ID('vw_StockActual', 'V') IS NOT NULL
    DROP VIEW vw_StockActual;
GO
CREATE VIEW vw_StockActual AS
SELECT 
    Id AS ProductoId, 
    Nombre, 
    Stock
FROM dbo.Productos;
GO

-- Vista: Total vendido por cliente
IF OBJECT_ID('vw_TotalVendidoPorCliente', 'V') IS NOT NULL
    DROP VIEW vw_TotalVendidoPorCliente;
GO
CREATE VIEW vw_TotalVendidoPorCliente AS
SELECT 
    c.Id AS ClienteId, 
    c.Nombre, 
    c.Email, 
    ISNULL(SUM(d.Cantidad * d.PrecioUnitario), 0) AS TotalVendido
FROM dbo.Clientes AS c 
LEFT OUTER JOIN dbo.Ventas AS v ON v.ClienteId = c.Id 
LEFT OUTER JOIN dbo.DetalleVenta AS d ON d.VentaId = v.Id
GROUP BY c.Id, c.Nombre, c.Email;
GO

/************************************************************/
/* 6. CREACIÓN DE PROCEDIMIENTOS ALMACENADOS    */
/************************************************************/

-- SP: Obtener Clientes
IF OBJECT_ID('sp_GetClients', 'P') IS NOT NULL
    DROP PROCEDURE sp_GetClients;
GO
CREATE PROCEDURE sp_GetClients
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, Nombre, Email FROM Clientes;
END;
GO

-- SP: Obtener Productos
IF OBJECT_ID('sp_GetProducts', 'P') IS NOT NULL
    DROP PROCEDURE sp_GetProducts;
GO
CREATE PROCEDURE sp_GetProducts
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, Nombre, Precio, Stock FROM Productos WHERE Stock > 0; -- Solo stock > 0
END;
GO

-- SP: Obtener Ventas
IF OBJECT_ID('sp_GetSales', 'P') IS NOT NULL
    DROP PROCEDURE sp_GetSales;
GO
CREATE PROCEDURE sp_GetSales
AS
BEGIN
    SET NOCOUNT ON;
    SELECT v.Id, v.Fecha, v.ClienteId, c.Nombre AS ClienteNombre
    FROM Ventas v
    JOIN Clientes c ON c.Id = v.ClienteId
    ORDER BY v.Fecha DESC;
END;
GO

-- SP: Obtener Ventas por Cliente
IF OBJECT_ID('sp_GetSalesByClient', 'P') IS NOT NULL
    DROP PROCEDURE sp_GetSalesByClient;
GO
CREATE PROCEDURE sp_GetSalesByClient
    @ClienteId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        v.Id AS VentaId,
        v.Fecha,
        d.Id AS DetalleId,
        d.ProductoId,
        p.Nombre AS ProductoNombre,
        d.Cantidad,
        d.PrecioUnitario,
        (d.Cantidad * d.PrecioUnitario) AS TotalLinea
    FROM Ventas v
    JOIN DetalleVenta d ON d.VentaId = v.Id
    JOIN Productos p ON p.Id = d.ProductoId
    WHERE v.ClienteId = @ClienteId
    ORDER BY v.Fecha DESC, v.Id DESC;
END;
GO

-- SP: Registrar Venta (Transaccional y con Validaciones)
IF OBJECT_ID('sp_RegisterSale', 'P') IS NOT NULL
    DROP PROCEDURE sp_RegisterSale;
GO
CREATE PROCEDURE sp_RegisterSale
    @ClienteId INT,
    @Detalles dbo.SaleDetailType READONLY
AS
BEGIN
    SET NOCOUNT ON;
    -- Declaramos el nivel de aislamiento para transacciones (buena práctica)
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED; 
    
    BEGIN TRY
        -- Validar cliente existe
        IF NOT EXISTS (SELECT 1 FROM Clientes WHERE Id = @ClienteId)
        BEGIN
            RAISERROR('Cliente no encontrado.', 16, 1);
            RETURN;
        END

        -- Validación: Verificar stock suficiente para todos los artículos
        IF EXISTS (
            SELECT 1
            FROM @Detalles d
            JOIN Productos p ON p.Id = d.ProductoId
            WHERE p.Stock < d.Cantidad
        )
        BEGIN
            RAISERROR('Stock insuficiente para uno o más productos.', 16, 1);
            RETURN;
        END

        -- Validación de Email
        DECLARE @Email NVARCHAR(320);
        SELECT @Email = Email FROM Clientes WHERE Id = @ClienteId;
        DECLARE @AtPos INT = CHARINDEX('@', @Email);
        IF @AtPos <= 1 OR CHARINDEX('.', @Email, @AtPos) <= @AtPos + 1
        BEGIN
            RAISERROR('Email de cliente inválido.', 16, 1);
            RETURN;
        END

        BEGIN TRANSACTION;

        -- 1. Insertar venta
        INSERT INTO Ventas (Fecha, ClienteId) VALUES (SYSUTCDATETIME(), @ClienteId);
        DECLARE @NewVentaId INT = SCOPE_IDENTITY();

        -- 2. Insertar detalles
        INSERT INTO DetalleVenta (VentaId, ProductoId, Cantidad, PrecioUnitario)
        SELECT @NewVentaId, ProductoId, Cantidad, PrecioUnitario FROM @Detalles;

        -- 3. Actualizar stock
        UPDATE p
        SET p.Stock = p.Stock - d.Cantidad
        FROM Productos p
        JOIN @Detalles d ON p.Id = d.ProductoId;

        COMMIT TRANSACTION;

        -- Devolver id de la venta creada
        SELECT @NewVentaId AS VentaId;
    END TRY
    BEGIN CATCH
        -- Si hay una transacción pendiente, se revierte
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;

        THROW; 
    END CATCH
END;
GO


/************************************************************/
/* 7. INSERCIÓN DE DATOS DE PRUEBA           */
/************************************************************/

-- Insertar Clientes
INSERT INTO dbo.Clientes (Nombre, Email) VALUES 
('Laura Gómez', 'laura.gomez@example.com'), 
('Pedro Martínez', 'pedro.martinez@example.com'), 
('Empresa XYZ', 'ventas@exyz.com');

-- Insertar Productos
INSERT INTO dbo.Productos (Nombre, Precio, Stock) VALUES 
('Teclado mecánico', 79.90, 50), 
('Mouse inalámbrico', 39.50, 100), 
('Monitor 24"', 149.00, 30), 
('Auriculares', 59.99, 75), 
('Mochila para laptop', 49.00, 40);

-- Limpieza
SET NOCOUNT OFF;
GO