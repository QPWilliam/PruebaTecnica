-- Creación de tablas (ejemplo básico)
CREATE TABLE Clientes (
    Id INT IDENTITY PRIMARY KEY,
    Nombre NVARCHAR(200) NOT NULL,
    Email NVARCHAR(200) NOT NULL
);

CREATE TABLE Productos (
    Id INT IDENTITY PRIMARY KEY,
    Nombre NVARCHAR(200) NOT NULL,
    Precio DECIMAL(18,2) NOT NULL,
    Stock INT NOT NULL
);

CREATE TABLE Ventas (
    Id INT IDENTITY PRIMARY KEY,
    Fecha DATETIME NOT NULL DEFAULT GETDATE(),
    ClienteId INT NOT NULL REFERENCES Clientes(Id)
);

CREATE TABLE VentaDetalles (
    Id INT IDENTITY PRIMARY KEY,
    VentaId INT NOT NULL REFERENCES Ventas(Id),
    ProductoId INT NOT NULL REFERENCES Productos(Id),
    Cantidad INT NOT NULL,
    PrecioUnitario DECIMAL(18,2) NOT NULL
);

-- Tipo TVP para registrar venta
CREATE TYPE dbo.SaleDetailType AS TABLE (
    ProductoId INT,
    Cantidad INT,
    PrecioUnitario DECIMAL(18,2)
);

-- Ejemplo de SP (esqueleto)
CREATE PROCEDURE dbo.sp_RegisterSale
    @ClienteId INT,
    @Detalles dbo.SaleDetailType READONLY
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;
    -- Insertar venta
    INSERT INTO Ventas(Fecha, ClienteId) VALUES (GETDATE(), @ClienteId);
    DECLARE @VentaId INT = SCOPE_IDENTITY();

    -- Insertar detalles
    INSERT INTO VentaDetalles (VentaId, ProductoId, Cantidad, PrecioUnitario)
    SELECT @VentaId, ProductoId, Cantidad, PrecioUnitario FROM @Detalles;

    -- Retornar id creado
    SELECT @VentaId;
    COMMIT TRANSACTION;
END;
GO

-- Datos de ejemplo
INSERT INTO Clientes (Nombre, Email) VALUES ('Juan Perez', 'juan@example.com'), ('María López', 'maria@example.com');
INSERT INTO Productos (Nombre, Precio, Stock) VALUES ('Camiseta', 15.50, 100), ('Gorra', 9.99, 50);