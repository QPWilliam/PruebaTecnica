# Prueba técnica — Sistema de Ventas

Este repositorio contiene la prueba técnica presentada para un proceso de selección. Implementa un Backend en ASP.NET Core (.NET 10) que expone una API para gestionar ventas y un Frontend con Razor Pages para registrar ventas desde la UI.

## Resumen
- Backend: API REST en ASP.NET Core (.NET 10). Controlador principal: `Backend/Controllers/VentasController.cs`. DTOs en `Backend/Models`.
- Persistencia: ADO.NET con Stored Procedures. Para enviar los detalles de venta se usa un TVP (`dbo.SaleDetailType`).
- Frontend: Razor Pages (carpeta `Frontend/Pages`) con una página de ejemplo para registrar ventas.

Entregables:
- Modelo relacional: `database/ModeloRelacional.png`
- Script SQL: `database/init.sql`.
- API: carpeta `Backend`.
- Web: carpeta `Frontend`.

Ejecución:
- Backend: ir a `Backend` y ejecutar `dotnet run`.
- Frontend: ir a `Frontend` y ejecutar `dotnet run`.
- Asegurar connection string en `Backend/appsettings.json`.